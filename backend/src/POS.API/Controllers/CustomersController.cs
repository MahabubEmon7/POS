using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.Common.Interfaces;
using POS.Application.Features.Customers;
using POS.Domain.Entities;
using POS.Domain.Enums;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CustomersController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;

    public CustomersController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CustomerDto>>> GetAll(
        [FromQuery] bool activeOnly = false,
        CancellationToken cancellationToken = default)
    {
        var items = activeOnly
            ? await _unitOfWork.Customers.GetActiveAsync(cancellationToken)
            : await _unitOfWork.Customers.GetAllAsync(cancellationToken);

        return Ok(items
            .OrderBy(c => c.Name)
            .Select(MapDto)
            .ToList());
    }

    [HttpGet("by-phone/{phone}")]
    public async Task<ActionResult<CustomerDto>> GetByPhone(
        string phone,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return BadRequest();
        }

        var customer = await _unitOfWork.Customers.GetByPhoneAsync(phone, cancellationToken);
        if (customer is null)
        {
            return NotFound();
        }

        return Ok(MapDto(customer));
    }

    [HttpGet("{id:guid}/history")]
    public async Task<ActionResult<CustomerHistoryDto>> GetHistory(
        Guid id,
        CancellationToken cancellationToken)
    {
        var customer = await _unitOfWork.Customers.GetByIdAsync(id, cancellationToken);
        if (customer is null)
        {
            return NotFound();
        }

        var branchIdStr = User.FindFirstValue("branchId");
        var allInvoices = Guid.TryParse(branchIdStr, out var branchId)
            ? await _unitOfWork.Sales.GetRecentByBranchAsync(branchId, 200, cancellationToken)
            : [];

        var customerInvoices = allInvoices
            .Where(i => i.CustomerId == id || (!string.IsNullOrWhiteSpace(customer.Phone) && i.CustomerPhone == customer.Phone))
            .OrderByDescending(i => i.SoldAtUtc)
            .Select(i => new CustomerInvoiceSummaryDto(
                i.Id,
                i.InvoiceNumber,
                i.SoldAtUtc,
                i.TotalAmount,
                i.PaidAmount,
                i.DueAmount,
                i.Items.Count))
            .ToList();

        var totalVisits = customerInvoices.Count;
        var totalSpent = customerInvoices.Sum(i => i.TotalAmount);
        var isVip = totalVisits >= 5 || totalSpent >= 20000m;

        return Ok(new CustomerHistoryDto(
            MapDto(customer),
            totalVisits,
            totalSpent,
            isVip,
            customerInvoices));
    }

    [HttpGet("{id:guid}/payments")]
    public async Task<ActionResult<IReadOnlyList<CustomerDuePaymentDto>>> GetDuePayments(
        Guid id,
        CancellationToken cancellationToken)
    {
        var customer = await _unitOfWork.Customers.GetByIdWithPaymentsAsync(id, cancellationToken);
        if (customer is null)
        {
            return NotFound();
        }

        return Ok(customer.DuePayments
            .Select(p => new CustomerDuePaymentDto(
                p.Id,
                p.Amount,
                p.Method.ToString(),
                p.Reference,
                p.Notes,
                p.CollectedByUser?.FullName ?? string.Empty,
                p.PaidAtUtc))
            .ToList());
    }

    [HttpPost]
    public async Task<ActionResult<CustomerDto>> Create(
        [FromBody] SaveCustomerRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Customer name is required." });
        }

        var entity = new Customer
        {
            Name = request.Name.Trim(),
            Phone = request.Phone?.Trim(),
            Email = request.Email?.Trim(),
            Address = request.Address?.Trim(),
            CreditLimit = Math.Max(0, request.CreditLimit),
            CurrentDue = 0,
            IsActive = request.IsActive
        };

        await _unitOfWork.Customers.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetAll), new { id = entity.Id }, MapDto(entity));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CustomerDto>> Update(
        Guid id,
        [FromBody] SaveCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var entity = await _unitOfWork.Customers.GetByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Customer name is required." });
        }

        entity.Name = request.Name.Trim();
        entity.Phone = request.Phone?.Trim();
        entity.Email = request.Email?.Trim();
        entity.Address = request.Address?.Trim();
        entity.CreditLimit = Math.Max(0, request.CreditLimit);
        entity.IsActive = request.IsActive;

        _unitOfWork.Customers.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Ok(MapDto(entity));
    }

    [HttpPost("{id:guid}/collect-due")]
    public async Task<ActionResult<CustomerDto>> CollectDue(
        Guid id,
        [FromBody] CollectDueRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Amount <= 0)
        {
            return BadRequest(new { message = "Collection amount must be positive." });
        }

        if (!Enum.TryParse<PaymentMethod>(request.Method, ignoreCase: true, out var method))
        {
            return BadRequest(new { message = "Invalid payment method." });
        }

        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
            !Guid.TryParse(User.FindFirstValue("branchId"), out var branchId))
        {
            return Unauthorized();
        }

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            var customer = await _unitOfWork.Customers.GetByIdAsync(id, cancellationToken);
            if (customer is null)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                return NotFound();
            }

            if (request.Amount > customer.CurrentDue)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                return BadRequest(new { message = $"Amount exceeds current due ({customer.CurrentDue:0.00})." });
            }

            customer.CurrentDue -= request.Amount;
            _unitOfWork.Customers.Update(customer);

            var payment = new CustomerDuePayment
            {
                CustomerId = customer.Id,
                BranchId = branchId,
                Amount = request.Amount,
                Method = method,
                Reference = request.Reference?.Trim(),
                Notes = request.Notes?.Trim(),
                CollectedByUserId = userId,
                PaidAtUtc = DateTime.UtcNow
            };

            await _unitOfWork.Repository<CustomerDuePayment>().AddAsync(payment, cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            return Ok(MapDto(customer));
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var entity = await _unitOfWork.Customers.GetByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return NotFound();
        }

        if (entity.CurrentDue > 0)
        {
            return BadRequest(new { message = "Cannot delete customer with unpaid due balance." });
        }

        _unitOfWork.Customers.Remove(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static CustomerDto MapDto(Customer c) => new(
        c.Id,
        c.Name,
        c.Phone,
        c.Email,
        c.Address,
        c.CreditLimit,
        c.CurrentDue,
        c.LoyaltyPoints,
        c.IsActive);
}
