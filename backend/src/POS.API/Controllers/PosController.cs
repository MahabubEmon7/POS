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
        var autoCreatedCustomer = false;
        if (request.CustomerId.HasValue)
        {
            customer = await _unitOfWork.Customers.GetByIdAsync(request.CustomerId.Value, cancellationToken);
            if (customer is null)
            {
                return BadRequest(new { message = "Selected customer not found." });
            }
        }
        else if (!string.IsNullOrWhiteSpace(request.CustomerPhone))
        {
            var phone = request.CustomerPhone.Trim();
            customer = await _unitOfWork.Customers.GetByPhoneAsync(phone, cancellationToken);
            if (customer is null)
            {
                customer = new Customer
                {
                    Name = string.IsNullOrWhiteSpace(request.CustomerName)
                        ? $"Customer {phone}"
                        : request.CustomerName.Trim(),
                    Phone = phone,
                    IsActive = true
                };
                autoCreatedCustomer = true;
            }
        }

        if (customer is null && parsedPayments.Count == 0)
        {
            return BadRequest(new { message = "At least one payment method is required for walk-in sales." });
        }

        var barcodesToInvalidate = new List<string>();
        var invoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            if (autoCreatedCustomer && customer is not null)
            {
                await _unitOfWork.Customers.AddAsync(customer, cancellationToken);
            }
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

                var bs = await _unitOfWork.BranchStocks.GetAsync(branchId, product.Id, cancellationToken);
                var availableStock = bs?.StockQuantity ?? 0m;

                if (availableStock < itemReq.Quantity)
                {
                    await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                    return BadRequest(new
                    {
                        message = $"Insufficient stock for '{product.Name}'. Available in this branch: {availableStock}."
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

                bs!.StockQuantity -= itemReq.Quantity;
                _unitOfWork.BranchStocks.Update(bs);

                product.StockQuantity = Math.Max(0, product.StockQuantity - itemReq.Quantity);
                _unitOfWork.Products.Update(product);

                await _unitOfWork.StockLedgers.AddAsync(new StockLedger
                {
                    ProductId = product.Id,
                    BranchId = branchId,
                    MovementType = StockMovementType.SaleOut,
                    QuantityChange = -itemReq.Quantity,
                    BalanceAfter = bs.StockQuantity,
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

            // Apply Promo Code discount if provided
            decimal promoDiscount = 0m;
            if (!string.IsNullOrWhiteSpace(request.PromoCode))
            {
                var codeNorm = request.PromoCode.Trim().ToUpperInvariant();
                var promo = await _unitOfWork.Repository<PromoCode>().FirstOrDefaultAsync(
                    p => p.Code.ToUpper() == codeNorm && p.IsActive, cancellationToken);

                if (promo is null || (promo.ExpiresAtUtc.HasValue && promo.ExpiresAtUtc.Value < DateTime.UtcNow))
                {
                    await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                    return BadRequest(new { message = $"Promo code '{codeNorm}' is invalid or expired." });
                }

                if (subTotal < promo.MinOrderAmount)
                {
                    await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                    return BadRequest(new { message = $"Minimum order {promo.MinOrderAmount:0.00} required for '{codeNorm}'." });
                }

                promoDiscount = Math.Round(subTotal * (promo.DiscountPercent / 100m), 2);
                if (promo.MaxDiscountAmount > 0)
                {
                    promoDiscount = Math.Min(promoDiscount, promo.MaxDiscountAmount);
                }

                invoice.PromoCode = promo.Code;
            }

            // Apply Loyalty Points redemption if requested
            decimal loyaltyRedeemed = 0m;
            if (request.LoyaltyPointsToRedeem > 0)
            {
                if (customer is null)
                {
                    await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                    return BadRequest(new { message = "Select a registered customer to redeem loyalty points." });
                }

                if (request.LoyaltyPointsToRedeem > customer.LoyaltyPoints)
                {
                    await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                    return BadRequest(new { message = $"Insufficient loyalty points (Available: {customer.LoyaltyPoints:0})." });
                }

                loyaltyRedeemed = Math.Round(request.LoyaltyPointsToRedeem, 2);
                customer.LoyaltyPoints -= loyaltyRedeemed;
            }

            var totalDiscount = itemDiscounts + invoice.DiscountAmount + promoDiscount + loyaltyRedeemed;
            var grandTotal = Math.Max(0, Math.Round(subTotal - totalDiscount + totalTax, 2));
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
            }

            // Award loyalty points (1 point per 100 spent) for registered customers
            decimal loyaltyEarned = 0m;
            if (customer is not null)
            {
                loyaltyEarned = Math.Floor(grandTotal / 100m);
                customer.LoyaltyPoints += loyaltyEarned;
                if (!autoCreatedCustomer)
                {
                    _unitOfWork.Customers.Update(customer);
                }
            }

            invoice.SubTotal = subTotal;
            invoice.DiscountAmount += promoDiscount;
            invoice.TaxAmount = totalTax;
            invoice.TotalAmount = grandTotal;
            invoice.PaidAmount = paidTotal;
            invoice.DueAmount = dueAmount;
            invoice.LoyaltyPointsEarned = loyaltyEarned;
            invoice.LoyaltyPointsRedeemed = loyaltyRedeemed;
            invoice.ChangeAmount = Math.Max(0, Math.Round(paidTotal - grandTotal, 2));
            invoice.Payments = parsedPayments;

            await _unitOfWork.Sales.AddAsync(invoice, cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            await _productCache.InvalidateBarcodesAsync(branchId, barcodesToInvalidate);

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
        inv.PromoCode,
        inv.LoyaltyPointsEarned,
        inv.LoyaltyPointsRedeemed,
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
