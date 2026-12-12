using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Application.Common.Interfaces;
using POS.Application.Features.Pos;
using POS.Domain.Entities;
using POS.Domain.Enums;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PosController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IProductCacheService _productCache;
    private readonly IHoldCartService _holdCartService;

    public PosController(
        IUnitOfWork unitOfWork,
        IProductCacheService productCache,
        IHoldCartService holdCartService)
    {
        _unitOfWork = unitOfWork;
        _productCache = productCache;
        _holdCartService = holdCartService;
    }

    [HttpGet("invoices")]
    public async Task<ActionResult<IReadOnlyList<SalesInvoiceDto>>> GetRecentInvoices(
        [FromQuery] int take = 50,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(User.FindFirstValue("branchId"), out var branchId))
        {
            return Unauthorized();
        }

        var list = await _unitOfWork.Sales.GetRecentByBranchAsync(branchId, take, cancellationToken);
        return Ok(list.Select(MapInvoiceDto).ToList());
    }

    [HttpGet("invoices/{id:guid}")]
    public async Task<ActionResult<SalesInvoiceDto>> GetInvoice(Guid id, CancellationToken cancellationToken)
    {
        var invoice = await _unitOfWork.Sales.GetByIdWithDetailsAsync(id, cancellationToken);
        if (invoice is null)
        {
            return NotFound();
        }

        return Ok(MapInvoiceDto(invoice));
    }

    [HttpPost("checkout")]
    public async Task<ActionResult<SalesInvoiceDto>> Checkout(
        [FromBody] CheckoutRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Items is null || request.Items.Count == 0)
        {
            return BadRequest(new { message = "Cart is empty." });
        }

        if (request.Items.Any(i => i.Quantity <= 0))
        {
            return BadRequest(new { message = "Item quantity must be greater than zero." });
        }

        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
            !Guid.TryParse(User.FindFirstValue("branchId"), out var branchId))
        {
            return Unauthorized();
        }

        var openShift = await _unitOfWork.Shifts.GetOpenShiftForUserAsync(userId, cancellationToken);
        if (openShift is null)
        {
            return BadRequest(new { message = "Please open a shift before completing a sale." });
        }

        var parsedPayments = new List<Payment>();
        foreach (var pReq in request.Payments ?? [])
        {
            if (pReq.Amount <= 0)
            {
                return BadRequest(new { message = "Payment amount must be positive." });
            }

            if (!Enum.TryParse<PaymentMethod>(pReq.Method, ignoreCase: true, out var method))
            {
                return BadRequest(new { message = $"Unsupported payment method '{pReq.Method}'." });
            }

            parsedPayments.Add(new Payment
            {
                Method = method,
                Amount = pReq.Amount,
                Reference = pReq.Reference?.Trim()
            });
        }

        Customer? customer = null;
        if (request.CustomerId.HasValue)
        {
            customer = await _unitOfWork.Customers.GetByIdAsync(request.CustomerId.Value, cancellationToken);
            if (customer is null)
            {
                return BadRequest(new { message = "Selected customer not found." });
            }
        }
        else if (parsedPayments.Count == 0)
        {
            return BadRequest(new { message = "At least one payment method is required for walk-in sales." });
        }

        var barcodesToInvalidate = new List<string>();
        var invoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            var invoice = new SalesInvoice
            {
                InvoiceNumber = invoiceNumber,
                ShiftId = openShift.Id,
                BranchId = branchId,
                CashierUserId = userId,
                CustomerId = customer?.Id,
                CustomerName = customer?.Name ?? (string.IsNullOrWhiteSpace(request.CustomerName) ? "Walk-in Customer" : request.CustomerName.Trim()),
                CustomerPhone = customer?.Phone ?? request.CustomerPhone?.Trim(),
                SoldAtUtc = DateTime.UtcNow,
                DiscountAmount = Math.Max(0, request.DiscountAmount),
                Notes = request.Notes?.Trim()
            };

            decimal subTotal = 0m;
            decimal totalTax = 0m;

            foreach (var itemReq in request.Items)
            {
                var product = await _unitOfWork.Products.GetByIdWithDetailsAsync(itemReq.ProductId, cancellationToken);
                if (product is null || !product.IsActive)
                {
                    await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                    return BadRequest(new { message = $"Product {itemReq.ProductId} is unavailable." });
                }

                if (product.StockQuantity < itemReq.Quantity)
                {
                    await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                    return BadRequest(new
                    {
                        message = $"Insufficient stock for '{product.Name}'. Available: {product.StockQuantity}."
                    });
                }

                var gross = Math.Round(product.SellingPrice * itemReq.Quantity, 2);
                var lineDiscount = Math.Clamp(itemReq.DiscountAmount, 0, gross);
                var taxable = gross - lineDiscount;
                var lineTax = Math.Round(taxable * (product.TaxRatePercent / 100m), 2);
                var lineTotal = taxable + lineTax;

                subTotal += gross;
                totalTax += lineTax;

                invoice.Items.Add(new SalesInvoiceItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Sku = product.Sku,
                    Quantity = itemReq.Quantity,
                    UnitPrice = product.SellingPrice,
                    TaxRatePercent = product.TaxRatePercent,
                    TaxAmount = lineTax,
                    DiscountAmount = lineDiscount,
                    LineTotal = lineTotal
                });

                product.StockQuantity -= itemReq.Quantity;
                _unitOfWork.Products.Update(product);

                await _unitOfWork.StockLedgers.AddAsync(new StockLedger
                {
                    ProductId = product.Id,
                    BranchId = branchId,
                    MovementType = StockMovementType.SaleOut,
                    QuantityChange = -itemReq.Quantity,
                    BalanceAfter = product.StockQuantity,
                    UnitCost = product.CostPrice,
                    ReferenceType = "Sale",
                    ReferenceId = invoice.Id,
                    ReferenceNumber = invoiceNumber,
                    Notes = $"POS Sale ({openShift.CounterName})",
                    CreatedByUserId = userId
                }, cancellationToken);

                barcodesToInvalidate.Add(product.PrimaryBarcode);
                barcodesToInvalidate.AddRange(product.Barcodes.Select(b => b.Barcode));
            }

            var itemDiscounts = invoice.Items.Sum(i => i.DiscountAmount);
            var grandTotal = Math.Max(0, Math.Round(subTotal - itemDiscounts - invoice.DiscountAmount + totalTax, 2));
            var paidTotal = parsedPayments.Sum(p => p.Amount);
            var dueAmount = Math.Max(0, Math.Round(grandTotal - paidTotal, 2));

            if (dueAmount > 0)
            {
                if (customer is null)
                {
                    await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                    return BadRequest(new
                    {
                        message = $"Paid amount ({paidTotal:0.00}) is less than total ({grandTotal:0.00}). Select a customer for due sale."
                    });
                }

                if (customer.CreditLimit > 0 && customer.CurrentDue + dueAmount > customer.CreditLimit)
                {
                    await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                    return BadRequest(new
                    {
                        message = $"Customer credit limit ({customer.CreditLimit:0.00}) exceeded."
                    });
                }

                customer.CurrentDue += dueAmount;
                _unitOfWork.Customers.Update(customer);
            }

            invoice.SubTotal = subTotal;
            invoice.TaxAmount = totalTax;
            invoice.TotalAmount = grandTotal;
            invoice.PaidAmount = paidTotal;
            invoice.DueAmount = dueAmount;
            invoice.ChangeAmount = Math.Max(0, Math.Round(paidTotal - grandTotal, 2));
            invoice.Payments = parsedPayments;

            await _unitOfWork.Sales.AddAsync(invoice, cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            await _productCache.InvalidateBarcodesAsync(barcodesToInvalidate);

            var saved = await _unitOfWork.Sales.GetByIdWithDetailsAsync(invoice.Id, cancellationToken);
            return CreatedAtAction(nameof(GetInvoice), new { id = invoice.Id }, MapInvoiceDto(saved!));
        }
        catch (DbUpdateConcurrencyException)
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            return Conflict(new { message = "Stock changed concurrently. Please retry checkout." });
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }

    // --- Hold / Recall Cart (Redis) ---

    [HttpGet("hold")]
    public async Task<ActionResult<IReadOnlyList<HoldCartDto>>> GetHeldCarts()
    {
        if (!Guid.TryParse(User.FindFirstValue("branchId"), out var branchId))
        {
            return Unauthorized();
        }

        return Ok(await _holdCartService.GetAllAsync(branchId));
    }

    [HttpPost("hold")]
    public async Task<ActionResult<HoldCartDto>> HoldCart([FromBody] HoldCartRequest request)
    {
        if (request.Items is null || request.Items.Count == 0)
        {
            return BadRequest(new { message = "Cannot hold an empty cart." });
        }

        if (!Guid.TryParse(User.FindFirstValue("branchId"), out var branchId))
        {
            return Unauthorized();
        }

        var cashierName = User.FindFirstValue(ClaimTypes.Name) ?? "Cashier";
        var held = await _holdCartService.SaveAsync(branchId, cashierName, request);
        return Ok(held);
    }

    [HttpDelete("hold/{holdId}")]
    public async Task<IActionResult> DeleteHeldCart(string holdId)
    {
        if (!Guid.TryParse(User.FindFirstValue("branchId"), out var branchId))
        {
            return Unauthorized();
        }

        await _holdCartService.DeleteAsync(branchId, holdId);
        return NoContent();
    }

    private static SalesInvoiceDto MapInvoiceDto(SalesInvoice inv) => new(
        inv.Id,
        inv.InvoiceNumber,
        inv.Branch?.Name ?? string.Empty,
        inv.Shift?.CounterName ?? string.Empty,
        inv.CashierUser?.FullName ?? string.Empty,
        inv.CustomerName,
        inv.CustomerPhone,
        inv.SoldAtUtc,
        inv.SubTotal,
        inv.DiscountAmount,
        inv.TaxAmount,
        inv.TotalAmount,
        inv.PaidAmount,
        inv.DueAmount,
        inv.ChangeAmount,
        inv.Notes,
        inv.Items.Select(i => new SalesInvoiceItemDto(
            i.ProductId,
            i.ProductName,
            i.Sku,
            i.Quantity,
            i.UnitPrice,
            i.TaxRatePercent,
            i.TaxAmount,
            i.DiscountAmount,
            i.LineTotal)).ToList(),
        inv.Payments.Select(p => new PaymentDto(
            p.Method.ToString(),
            p.Amount,
            p.Reference)).ToList());
}
