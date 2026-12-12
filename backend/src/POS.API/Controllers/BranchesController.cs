using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.Common.Interfaces;
using POS.Application.Features.Branches;
using POS.Domain.Entities;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SuperAdmin")]
public class BranchesController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;

    public BranchesController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BranchDto>>> GetAll(CancellationToken cancellationToken)
    {
        var items = await _unitOfWork.Repository<Branch>().GetAllAsync(cancellationToken);
        return Ok(items
            .OrderBy(b => b.Name)
            .Select(b => new BranchDto(b.Id, b.Name, b.Code, b.Address, b.Phone, b.IsActive))
            .ToList());
    }

    [HttpPost]
    public async Task<ActionResult<BranchDto>> Create(
        [FromBody] SaveBranchRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Code))
        {
            return BadRequest(new { message = "Branch name and code are required." });
        }

        var code = request.Code.Trim().ToUpperInvariant();
        var exists = await _unitOfWork.Repository<Branch>().ExistsAsync(
            b => b.Code.ToUpper() == code, cancellationToken);
        if (exists)
        {
            return Conflict(new { message = $"Branch code '{code}' already exists." });
        }

        var entity = new Branch
        {
            Name = request.Name.Trim(),
            Code = code,
            Address = request.Address?.Trim(),
            Phone = request.Phone?.Trim(),
            IsActive = request.IsActive
        };

        await _unitOfWork.Repository<Branch>().AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Ok(new BranchDto(entity.Id, entity.Name, entity.Code, entity.Address, entity.Phone, entity.IsActive));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<BranchDto>> Update(
        Guid id,
        [FromBody] SaveBranchRequest request,
        CancellationToken cancellationToken)
    {
        var entity = await _unitOfWork.Repository<Branch>().GetByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Code))
        {
            return BadRequest(new { message = "Branch name and code are required." });
        }

        var code = request.Code.Trim().ToUpperInvariant();
        var exists = await _unitOfWork.Repository<Branch>().ExistsAsync(
            b => b.Id != id && b.Code.ToUpper() == code, cancellationToken);
        if (exists)
        {
            return Conflict(new { message = $"Branch code '{code}' already exists." });
        }

        entity.Name = request.Name.Trim();
        entity.Code = code;
        entity.Address = request.Address?.Trim();
        entity.Phone = request.Phone?.Trim();
        entity.IsActive = request.IsActive;

        _unitOfWork.Repository<Branch>().Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Ok(new BranchDto(entity.Id, entity.Name, entity.Code, entity.Address, entity.Phone, entity.IsActive));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var entity = await _unitOfWork.Repository<Branch>().GetByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return NotFound();
        }

        var hasUsers = await _unitOfWork.Users.ExistsAsync(u => u.BranchId == id, cancellationToken);
        if (hasUsers)
        {
            return BadRequest(new { message = "Cannot delete branch with assigned users." });
        }

        _unitOfWork.Repository<Branch>().Remove(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
