using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.Common.Interfaces;
using POS.Application.Features.Enterprise;
using POS.Application.Features.Inventory;
using POS.Domain.Entities;
using POS.Domain.Enums;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class InventoryController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IProductCacheService _productCache;

    public InventoryController(IUnitOfWork unitOfWork, IProductCacheService productCache)
    {
        _unitOfWork = unitOfWork;
        _productCache = productCache;
    }

    [HttpGet("ledger")]
    public async Task<ActionResult<IReadOnlyList<StockLedgerDto>>> GetLedger(
        [FromQuery] Guid? productId,
        [FromQuery] int take = 100,
        CancellationToken cancellationToken = default)
    {
        var entries = await _unitOfWork.StockLedgers.GetRecentAsync(productId, take, cancellationToken);
        return Ok(entries.Select(sl => new StockLedgerDto(
            sl.Id,
            sl.ProductId,
            sl.Product?.Name ?? string.Empty,
            sl.Product?.Sku ?? string.Empty,
            sl.MovementType.ToString(),
            sl.QuantityChange,
            sl.BalanceAfter,
            sl.UnitCost,
            sl.ReferenceType,
            sl.ReferenceNumber,
            sl.Notes,
            sl.CreatedByUser?.FullName ?? string.Empty,
            sl.CreatedAtUtc)).ToList());
    }

    [HttpGet("low-stock")]
    public async Task<ActionResult<IReadOnlyList<LowStockProductDto>>> GetLowStock(
        CancellationToken cancellationToken = default)
    {
        var products = await _unitOfWork.Products.SearchAsync(null, null, activeOnly: true, cancellationToken);
        var low = products
            .Where(p => p.StockQuantity <= p.ReorderLevel)
            .OrderBy(p => p.StockQuantity)
            .Select(p => new LowStockProductDto(
                p.Id,
                p.Name,
                p.Sku,
                p.PrimaryBarcode,
                p.Category?.Name ?? string.Empty,
                p.Unit?.ShortName ?? string.Empty,
                p.StockQuantity,
                p.ReorderLevel))
            .ToList();

        return Ok(low);
    }

    [HttpGet("expiring")]
    public async Task<ActionResult<IReadOnlyList<ExpiringProductDto>>> GetExpiring(
        [FromQuery] int days = 30,
        CancellationToken cancellationToken = default)
    {
        var cutoff = DateTime.UtcNow.Date.AddDays(Math.Max(1, days));
        var products = await _unitOfWork.Products.SearchAsync(null, null, activeOnly: true, cancellationToken);
        var expiring = products
            .Where(p => p.ExpiryDateUtc.HasValue && p.ExpiryDateUtc.Value.Date <= cutoff && p.StockQuantity > 0)
            .OrderBy(p => p.ExpiryDateUtc)
            .Select(p => new ExpiringProductDto(
                p.Id,
                p.Name,
                p.Sku,
                p.BatchNumber,
                p.ExpiryDateUtc!.Value,
                p.StockQuantity,
                p.Unit?.ShortName ?? string.Empty,
                (int)(p.ExpiryDateUtc!.Value.Date - DateTime.UtcNow.Date).TotalDays))
            .ToList();

        return Ok(expiring);
    }

    [HttpPost("adjust")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<StockLedgerDto>> AdjustStock(
        [FromBody] StockAdjustmentRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Quantity <= 0)
        {
            return BadRequest(new { message = "Adjustment quantity must be greater than zero." });
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return BadRequest(new { message = "Adjustment reason is required." });
        }

        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
            !Guid.TryParse(User.FindFirstValue("branchId"), out var branchId))
        {
            return Unauthorized();
        }

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            var product = await _unitOfWork.Products.GetByIdWithDetailsAsync(request.ProductId, cancellationToken);
            if (product is null)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                return NotFound(new { message = "Product not found." });
            }

            var delta = request.IsIncrease ? request.Quantity : -request.Quantity;
            if (product.StockQuantity + delta < 0)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                return BadRequest(new { message = "Insufficient stock for decrease adjustment." });
            }

            product.StockQuantity += delta;
            _unitOfWork.Products.Update(product);

            var refNumber = $"ADJ-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
            var ledger = new StockLedger
            {
                ProductId = product.Id,
                BranchId = branchId,
                MovementType = request.IsIncrease
                    ? StockMovementType.AdjustmentIn
                    : StockMovementType.AdjustmentOut,
                QuantityChange = delta,
                BalanceAfter = product.StockQuantity,
                UnitCost = product.CostPrice,
                ReferenceType = request.Reason.Trim(),
                ReferenceNumber = refNumber,
                Notes = request.Notes?.Trim(),
                CreatedByUserId = userId
            };

            await _unitOfWork.StockLedgers.AddAsync(ledger, cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            var barcodes = product.Barcodes.Select(b => b.Barcode).Append(product.PrimaryBarcode);
            await _productCache.InvalidateBarcodesAsync(barcodes);

            return Ok(new StockLedgerDto(
                ledger.Id,
                product.Id,
                product.Name,
                product.Sku,
                ledger.MovementType.ToString(),
                ledger.QuantityChange,
                ledger.BalanceAfter,
                ledger.UnitCost,
                ledger.ReferenceType,
                ledger.ReferenceNumber,
                ledger.Notes,
                User.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
                ledger.CreatedAtUtc));
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }
}
