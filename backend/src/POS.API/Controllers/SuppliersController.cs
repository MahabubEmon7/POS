using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.Common.Interfaces;
using POS.Application.Features.Inventory;
using POS.Domain.Entities;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SuppliersController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;

    public SuppliersController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SupplierDto>>> GetAll(
        [FromQuery] bool activeOnly = false,
        CancellationToken cancellationToken = default)
    {
        var items = activeOnly
            ? await _unitOfWork.Suppliers.GetActiveAsync(cancellationToken)
            : await _unitOfWork.Suppliers.GetAllAsync(cancellationToken);

        return Ok(items
            .OrderBy(s => s.Name)
            .Select(s => new SupplierDto(
                s.Id, s.Name, s.ContactPerson, s.Phone, s.Email, s.Address, s.IsActive))
            .ToList());
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<SupplierDto>> Create(
        [FromBody] SaveSupplierRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Supplier name is required." });
        }

        var entity = new Supplier
        {
            Name = request.Name.Trim(),
            ContactPerson = request.ContactPerson?.Trim(),
            Phone = request.Phone?.Trim(),
            Email = request.Email?.Trim(),
            Address = request.Address?.Trim(),
            IsActive = request.IsActive
        };

        await _unitOfWork.Suppliers.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetAll), new { id = entity.Id },
            new SupplierDto(entity.Id, entity.Name, entity.ContactPerson, entity.Phone, entity.Email, entity.Address, entity.IsActive));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<SupplierDto>> Update(
        Guid id,
        [FromBody] SaveSupplierRequest request,
        CancellationToken cancellationToken)
    {
        var entity = await _unitOfWork.Suppliers.GetByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Supplier name is required." });
        }

        entity.Name = request.Name.Trim();
        entity.ContactPerson = request.ContactPerson?.Trim();
        entity.Phone = request.Phone?.Trim();
        entity.Email = request.Email?.Trim();
        entity.Address = request.Address?.Trim();
        entity.IsActive = request.IsActive;

        _unitOfWork.Suppliers.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Ok(new SupplierDto(
            entity.Id, entity.Name, entity.ContactPerson, entity.Phone, entity.Email, entity.Address, entity.IsActive));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var entity = await _unitOfWork.Suppliers.GetByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return NotFound();
        }

        var hasPurchases = await _unitOfWork.Purchases.ExistsAsync(p => p.SupplierId == id, cancellationToken);
        if (hasPurchases)
        {
            return BadRequest(new { message = "Cannot delete supplier with existing purchases." });
        }

        _unitOfWork.Suppliers.Remove(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
