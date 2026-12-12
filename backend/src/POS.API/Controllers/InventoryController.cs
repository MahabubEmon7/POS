using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.Common.Interfaces;
using POS.Application.Features.Branches;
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
        [FromQuery] Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var effectiveBranchId = ResolveBranchId(branchId);
        var products = await _unitOfWork.Products.SearchAsync(null, null, activeOnly: true, cancellationToken);
        var stockMap = await _unitOfWork.BranchStocks.GetBranchStockMapAsync(effectiveBranchId, cancellationToken);

        var low = products
            .Select(p =>
            {
                var bs = stockMap.GetValueOrDefault(p.Id);
                return new
                {
                    Product = p,
                    Stock = bs?.StockQuantity ?? 0m,
                    Reorder = bs?.ReorderLevel ?? p.ReorderLevel
                };
            })
            .Where(x => x.Stock <= x.Reorder)
            .OrderBy(x => x.Stock)
            .Select(x => new LowStockProductDto(
                x.Product.Id,
                x.Product.Name,
                x.Product.Sku,
                x.Product.PrimaryBarcode,
                x.Product.Category?.Name ?? string.Empty,
                x.Product.Unit?.ShortName ?? string.Empty,
                x.Stock,
                x.Reorder))
            .ToList();

        return Ok(low);
    }

    [HttpGet("expiring")]
    public async Task<ActionResult<IReadOnlyList<ExpiringProductDto>>> GetExpiring(
        [FromQuery] int days = 30,
        [FromQuery] Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var effectiveBranchId = ResolveBranchId(branchId);
        var cutoff = DateTime.UtcNow.Date.AddDays(Math.Max(1, days));
        var products = await _unitOfWork.Products.SearchAsync(null, null, activeOnly: true, cancellationToken);
        var stockMap = await _unitOfWork.BranchStocks.GetBranchStockMapAsync(effectiveBranchId, cancellationToken);

        var expiring = products
            .Where(p => p.ExpiryDateUtc.HasValue && p.ExpiryDateUtc.Value.Date <= cutoff)
            .Select(p => new { Product = p, Stock = stockMap.GetValueOrDefault(p.Id)?.StockQuantity ?? 0m })
            .Where(x => x.Stock > 0)
            .OrderBy(x => x.Product.ExpiryDateUtc)
            .Select(x => new ExpiringProductDto(
                x.Product.Id,
                x.Product.Name,
                x.Product.Sku,
                x.Product.BatchNumber,
                x.Product.ExpiryDateUtc!.Value,
                x.Stock,
                x.Product.Unit?.ShortName ?? string.Empty,
                (int)(x.Product.ExpiryDateUtc!.Value.Date - DateTime.UtcNow.Date).TotalDays))
            .ToList();

        return Ok(expiring);
    }

    [HttpPost("adjust")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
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

            var bs = await _unitOfWork.BranchStocks.GetAsync(branchId, product.Id, cancellationToken);
            var currentQty = bs?.StockQuantity ?? 0m;
            var delta = request.IsIncrease ? request.Quantity : -request.Quantity;

            if (currentQty + delta < 0)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                return BadRequest(new { message = $"Insufficient branch stock ({currentQty}) for decrease adjustment." });
            }

            if (bs is null)
            {
                bs = new BranchStock
                {
                    BranchId = branchId,
                    ProductId = product.Id,
                    StockQuantity = currentQty + delta,
                    ReorderLevel = product.ReorderLevel
                };
                await _unitOfWork.BranchStocks.AddAsync(bs, cancellationToken);
            }
            else
            {
                bs.StockQuantity += delta;
                _unitOfWork.BranchStocks.Update(bs);
            }

            product.StockQuantity = Math.Max(0, product.StockQuantity + delta);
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
                BalanceAfter = bs.StockQuantity,
                UnitCost = product.CostPrice,
                ReferenceType = request.Reason.Trim(),
                ReferenceNumber = refNumber,
                Notes = request.Notes?.Trim(),
                CreatedByUserId = userId
            };

            await _unitOfWork.StockLedgers.AddAsync(ledger, cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            var barcodes = product.Barcodes.Select(b => b.Barcode).Append(product.PrimaryBarcode);
            await _productCache.InvalidateBarcodesAsync(branchId, barcodes);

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

    [HttpPost("transfer")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<IActionResult> TransferStock(
        [FromBody] StockTransferRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Quantity <= 0)
        {
            return BadRequest(new { message = "Transfer quantity must be greater than zero." });
        }

        if (request.FromBranchId == request.ToBranchId)
        {
            return BadRequest(new { message = "Source and destination branches must be different." });
        }

        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return Unauthorized();
        }

        if (!User.IsInRole("SuperAdmin") && request.FromBranchId != ResolveBranchId(null))
        {
            return Forbid();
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

            var fromStock = await _unitOfWork.BranchStocks.GetAsync(request.FromBranchId, product.Id, cancellationToken);
            if (fromStock is null || fromStock.StockQuantity < request.Quantity)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                return BadRequest(new
                {
                    message = $"Insufficient stock in source branch (Available: {fromStock?.StockQuantity ?? 0})."
                });
            }

            var toStock = await _unitOfWork.BranchStocks.GetAsync(request.ToBranchId, product.Id, cancellationToken);
            if (toStock is null)
            {
                toStock = new BranchStock
                {
                    BranchId = request.ToBranchId,
                    ProductId = product.Id,
                    StockQuantity = request.Quantity,
                    ReorderLevel = product.ReorderLevel
                };
                await _unitOfWork.BranchStocks.AddAsync(toStock, cancellationToken);
            }
            else
            {
                toStock.StockQuantity += request.Quantity;
                _unitOfWork.BranchStocks.Update(toStock);
            }

            fromStock.StockQuantity -= request.Quantity;
            _unitOfWork.BranchStocks.Update(fromStock);

            var refNumber = $"TRF-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
            await _unitOfWork.StockLedgers.AddAsync(new StockLedger
            {
                ProductId = product.Id,
                BranchId = request.FromBranchId,
                MovementType = StockMovementType.AdjustmentOut,
                QuantityChange = -request.Quantity,
                BalanceAfter = fromStock.StockQuantity,
                UnitCost = product.CostPrice,
                ReferenceType = "BranchTransferOut",
                ReferenceNumber = refNumber,
                Notes = request.Notes?.Trim() ?? "Transferred out to another branch",
                CreatedByUserId = userId
            }, cancellationToken);

            await _unitOfWork.StockLedgers.AddAsync(new StockLedger
            {
                ProductId = product.Id,
                BranchId = request.ToBranchId,
                MovementType = StockMovementType.AdjustmentIn,
                QuantityChange = request.Quantity,
                BalanceAfter = toStock.StockQuantity,
                UnitCost = product.CostPrice,
                ReferenceType = "BranchTransferIn",
                ReferenceNumber = refNumber,
                Notes = request.Notes?.Trim() ?? "Transferred in from another branch",
                CreatedByUserId = userId
            }, cancellationToken);

            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            var barcodes = product.Barcodes.Select(b => b.Barcode).Append(product.PrimaryBarcode).ToList();
            await _productCache.InvalidateBarcodesAsync(request.FromBranchId, barcodes);
            await _productCache.InvalidateBarcodesAsync(request.ToBranchId, barcodes);

            return Ok(new { referenceNumber = refNumber, message = "Stock transferred successfully." });
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }

    private Guid ResolveBranchId(Guid? requestedBranchId)
    {
        if (requestedBranchId.HasValue && User.IsInRole("SuperAdmin"))
        {
            return requestedBranchId.Value;
        }

        return Guid.TryParse(User.FindFirstValue("branchId"), out var branchId)
            ? branchId
            : Guid.Empty;
    }
}
