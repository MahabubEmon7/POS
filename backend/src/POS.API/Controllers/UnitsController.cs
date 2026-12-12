using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.Common.Interfaces;
using POS.Application.Features.Catalog;
using POS.Domain.Entities;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UnitsController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;

    public UnitsController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UnitDto>>> GetAll(
        [FromQuery] bool activeOnly = false,
        CancellationToken cancellationToken = default)
    {
        var items = activeOnly
            ? await _unitOfWork.Units.GetActiveAsync(cancellationToken)
            : await _unitOfWork.Units.GetAllAsync(cancellationToken);

        return Ok(items
            .OrderBy(u => u.Name)
            .Select(u => new UnitDto(u.Id, u.Name, u.ShortName, u.IsActive))
            .ToList());
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<UnitDto>> Create(
        [FromBody] SaveUnitRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.ShortName))
        {
            return BadRequest(new { message = "Unit name and short name are required." });
        }

        var shortName = request.ShortName.Trim();
        var exists = await _unitOfWork.Units.ExistsAsync(
            u => u.ShortName.ToLower() == shortName.ToLower(), cancellationToken);
        if (exists)
        {
            return Conflict(new { message = "Unit with this short name already exists." });
        }

        var entity = new Unit
        {
            Name = request.Name.Trim(),
            ShortName = shortName,
            IsActive = request.IsActive
        };

        await _unitOfWork.Units.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetAll), new { id = entity.Id },
            new UnitDto(entity.Id, entity.Name, entity.ShortName, entity.IsActive));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<UnitDto>> Update(
        Guid id,
        [FromBody] SaveUnitRequest request,
        CancellationToken cancellationToken)
    {
        var entity = await _unitOfWork.Units.GetByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.ShortName))
        {
            return BadRequest(new { message = "Unit name and short name are required." });
        }

        var shortName = request.ShortName.Trim();
        var exists = await _unitOfWork.Units.ExistsAsync(
            u => u.Id != id && u.ShortName.ToLower() == shortName.ToLower(), cancellationToken);
        if (exists)
        {
            return Conflict(new { message = "Unit with this short name already exists." });
        }

        entity.Name = request.Name.Trim();
        entity.ShortName = shortName;
        entity.IsActive = request.IsActive;

        _unitOfWork.Units.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Ok(new UnitDto(entity.Id, entity.Name, entity.ShortName, entity.IsActive));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var entity = await _unitOfWork.Units.GetByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return NotFound();
        }

        var hasProducts = await _unitOfWork.Products.ExistsAsync(p => p.UnitId == id, cancellationToken);
        if (hasProducts)
        {
            return BadRequest(new { message = "Cannot delete unit that is used by products." });
        }

        _unitOfWork.Units.Remove(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
