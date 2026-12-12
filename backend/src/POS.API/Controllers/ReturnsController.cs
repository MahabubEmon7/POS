using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.Common.Interfaces;
using POS.Application.Features.Returns;
using POS.Domain.Entities;
using POS.Domain.Enums;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReturnsController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IProductCacheService _productCache;

    public ReturnsController(IUnitOfWork unitOfWork, IProductCacheService productCache)
    {
        _unitOfWork = unitOfWork;
        _productCache = productCache;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SalesReturnDto>>> GetRecent(
        [FromQuery] int take = 50,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(User.FindFirstValue("branchId"), out var branchId))
        {
            return Unauthorized();
        }

        var list = await _unitOfWork.Returns.GetRecentByBranchAsync(branchId, take, cancellationToken);
        return Ok(list.Select(sr => new SalesReturnDto(
            sr.Id,
            sr.ReturnNumber,
            sr.SalesInvoiceId,
            sr.SalesInvoice?.InvoiceNumber ?? string.Empty,
            sr.Reason,
            sr.TotalRefundAmount,
            sr.ReturnedAtUtc,
            sr.ProcessedByUser?.FullName ?? string.Empty,
            sr.Items.Select(i => new SalesReturnItemDto(
                i.ProductId,
                i.ProductName,
                i.Quantity,
                i.RefundAmount)).ToList())).ToList());
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<SalesReturnDto>> Create(
        [FromBody] CreateSalesReturnRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Items is null || request.Items.Count == 0)
        {
            return BadRequest(new { message = "At least one return item is required." });
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return BadRequest(new { message = "Return reason is required." });
        }

        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
            !Guid.TryParse(User.FindFirstValue("branchId"), out var branchId))
        {
            return Unauthorized();
        }

        var invoice = await _unitOfWork.Sales.GetByIdWithDetailsAsync(request.SalesInvoiceId, cancellationToken);
        if (invoice is null)
        {
            return NotFound(new { message = "Original invoice not found." });
        }

        var returnNumber = $"RET-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
        var barcodesToInvalidate = new List<string>();

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            var salesReturn = new SalesReturn
            {
                ReturnNumber = returnNumber,
                SalesInvoiceId = invoice.Id,
                BranchId = branchId,
                ProcessedByUserId = userId,
                Reason = request.Reason.Trim(),
                ReturnedAtUtc = DateTime.UtcNow
            };

            decimal totalRefund = 0m;

            foreach (var itemReq in request.Items)
            {
                if (itemReq.Quantity <= 0)
                {
                    await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                    return BadRequest(new { message = "Return quantity must be positive." });
                }

                var invItem = invoice.Items.FirstOrDefault(i => i.ProductId == itemReq.ProductId);
                if (invItem is null || itemReq.Quantity > invItem.Quantity)
                {
                    await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                    return BadRequest(new { message = "Return quantity exceeds sold quantity." });
                }

                var unitRefund = invItem.Quantity > 0
                    ? Math.Round(invItem.LineTotal / invItem.Quantity, 2)
                    : invItem.UnitPrice;
                var refundAmount = Math.Round(unitRefund * itemReq.Quantity, 2);
                totalRefund += refundAmount;

                salesReturn.Items.Add(new SalesReturnItem
                {
                    ProductId = invItem.ProductId,
                    ProductName = invItem.ProductName,
                    Quantity = itemReq.Quantity,
                    RefundAmount = refundAmount
                });

                var product = await _unitOfWork.Products.GetByIdWithDetailsAsync(invItem.ProductId, cancellationToken);
                if (product is not null)
                {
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
                    _unitOfWork.Products.Update(product);

                    await _unitOfWork.StockLedgers.AddAsync(new StockLedger
                    {
                        ProductId = product.Id,
                        BranchId = branchId,
                        MovementType = StockMovementType.ReturnIn,
                        QuantityChange = itemReq.Quantity,
                        BalanceAfter = bs.StockQuantity,
                        UnitCost = product.CostPrice,
                        ReferenceType = "SalesReturn",
                        ReferenceId = salesReturn.Id,
                        ReferenceNumber = returnNumber,
                        Notes = $"Return from {invoice.InvoiceNumber}: {request.Reason.Trim()}",
                        CreatedByUserId = userId
                    }, cancellationToken);

                    barcodesToInvalidate.Add(product.PrimaryBarcode);
                    barcodesToInvalidate.AddRange(product.Barcodes.Select(b => b.Barcode));
                }
            }

            salesReturn.TotalRefundAmount = totalRefund;
            await _unitOfWork.Returns.AddAsync(salesReturn, cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            await _productCache.InvalidateBarcodesAsync(branchId, barcodesToInvalidate);

            return Ok(new SalesReturnDto(
                salesReturn.Id,
                salesReturn.ReturnNumber,
                invoice.Id,
                invoice.InvoiceNumber,
                salesReturn.Reason,
                salesReturn.TotalRefundAmount,
                salesReturn.ReturnedAtUtc,
                User.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
                salesReturn.Items.Select(i => new SalesReturnItemDto(
                    i.ProductId,
                    i.ProductName,
                    i.Quantity,
                    i.RefundAmount)).ToList()));
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }
}
