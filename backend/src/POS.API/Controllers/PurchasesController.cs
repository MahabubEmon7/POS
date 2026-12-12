using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.Common.Interfaces;
using POS.Application.Features.Inventory;
using POS.Domain.Entities;
using POS.Domain.Enums;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SuperAdmin,Admin,Manager")]
public class PurchasesController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IProductCacheService _productCache;

    public PurchasesController(IUnitOfWork unitOfWork, IProductCacheService productCache)
    {
        _unitOfWork = unitOfWork;
        _productCache = productCache;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PurchaseDto>>> GetRecent(
        [FromQuery] int take = 50,
        CancellationToken cancellationToken = default)
    {
        var list = await _unitOfWork.Purchases.GetRecentAsync(take, cancellationToken);
        return Ok(list.Select(MapDto).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PurchaseDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var purchase = await _unitOfWork.Purchases.GetByIdWithDetailsAsync(id, cancellationToken);
        if (purchase is null)
        {
            return NotFound();
        }

        return Ok(MapDto(purchase));
    }

    [HttpPost]
    public async Task<ActionResult<PurchaseDto>> Create(
        [FromBody] CreatePurchaseRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Items is null || request.Items.Count == 0)
        {
            return BadRequest(new { message = "At least one purchase item is required." });
        }

        if (request.Items.Any(i => i.Quantity <= 0 || i.UnitCost < 0))
        {
            return BadRequest(new { message = "Quantity must be positive and unit cost cannot be negative." });
        }

        var supplier = await _unitOfWork.Suppliers.GetByIdAsync(request.SupplierId, cancellationToken);
        if (supplier is null)
        {
            return BadRequest(new { message = "Invalid supplier." });
        }

        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
            !Guid.TryParse(User.FindFirstValue("branchId"), out var branchId))
        {
            return Unauthorized();
        }

        var barcodesToInvalidate = new List<string>();
        var purchaseNumber = $"GRN-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            var purchase = new Purchase
            {
                PurchaseNumber = purchaseNumber,
                SupplierId = supplier.Id,
                BranchId = branchId,
                ReceivedByUserId = userId,
                PurchaseDateUtc = DateTime.UtcNow,
                DiscountAmount = Math.Max(0, request.DiscountAmount),
                PaidAmount = Math.Max(0, request.PaidAmount),
                Notes = request.Notes?.Trim()
            };

            decimal subTotal = 0m;

            foreach (var itemReq in request.Items)
            {
                var product = await _unitOfWork.Products.GetByIdWithDetailsAsync(itemReq.ProductId, cancellationToken);
                if (product is null)
                {
                    await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                    return BadRequest(new { message = $"Product {itemReq.ProductId} not found." });
                }

                var lineTotal = Math.Round(itemReq.Quantity * itemReq.UnitCost, 2);
                subTotal += lineTotal;

                purchase.Items.Add(new PurchaseItem
                {
                    ProductId = product.Id,
                    Quantity = itemReq.Quantity,
                    UnitCost = itemReq.UnitCost,
                    LineTotal = lineTotal
                });

                var bs = await _unitOfWork.BranchStocks.GetAsync(branchId, product.Id, cancellationToken);
                if (bs is null)
                {
                    bs = new BranchStock
                    {
                        BranchId = branchId,
                        ProductId = product.Id,
                        StockQuantity = itemReq.Quantity,
                        ReorderLevel = product.ReorderLevel
                    };
                    await _unitOfWork.BranchStocks.AddAsync(bs, cancellationToken);
                }
                else
                {
                    bs.StockQuantity += itemReq.Quantity;
                    _unitOfWork.BranchStocks.Update(bs);
                }

                product.StockQuantity += itemReq.Quantity;
                product.CostPrice = itemReq.UnitCost;
                _unitOfWork.Products.Update(product);

                await _unitOfWork.StockLedgers.AddAsync(new StockLedger
                {
                    ProductId = product.Id,
                    BranchId = branchId,
                    MovementType = StockMovementType.PurchaseIn,
                    QuantityChange = itemReq.Quantity,
                    BalanceAfter = bs.StockQuantity,
                    UnitCost = itemReq.UnitCost,
                    ReferenceType = "Purchase",
                    ReferenceId = purchase.Id,
                    ReferenceNumber = purchaseNumber,
                    Notes = $"GRN from {supplier.Name}",
                    CreatedByUserId = userId
                }, cancellationToken);

                barcodesToInvalidate.Add(product.PrimaryBarcode);
                barcodesToInvalidate.AddRange(product.Barcodes.Select(b => b.Barcode));
            }

            purchase.SubTotal = subTotal;
            purchase.TotalAmount = Math.Max(0, subTotal - purchase.DiscountAmount);

            await _unitOfWork.Purchases.AddAsync(purchase, cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            await _productCache.InvalidateBarcodesAsync(branchId, barcodesToInvalidate);

            var created = await _unitOfWork.Purchases.GetByIdWithDetailsAsync(purchase.Id, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = purchase.Id }, MapDto(created!));
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }

    private static PurchaseDto MapDto(Purchase p) => new(
        p.Id,
        p.PurchaseNumber,
        p.SupplierId,
        p.Supplier?.Name ?? string.Empty,
        p.PurchaseDateUtc,
        p.SubTotal,
        p.DiscountAmount,
        p.TotalAmount,
        p.PaidAmount,
        p.Notes,
        p.ReceivedByUser?.FullName ?? string.Empty,
        p.Items.Select(i => new PurchaseItemDto(
            i.Id,
            i.ProductId,
            i.Product?.Name ?? string.Empty,
            i.Product?.Sku ?? string.Empty,
            i.Quantity,
            i.UnitCost,
            i.LineTotal)).ToList());
}
