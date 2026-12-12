using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.Common.Interfaces;
using POS.Application.Features.Catalog;
using POS.Domain.Entities;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CategoriesController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;

    public CategoriesController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> GetAll(
        [FromQuery] bool activeOnly = false,
        CancellationToken cancellationToken = default)
    {
        var items = activeOnly
            ? await _unitOfWork.Categories.GetActiveAsync(cancellationToken)
            : await _unitOfWork.Categories.GetAllAsync(cancellationToken);

        return Ok(items
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Description, c.IsActive))
            .ToList());
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<CategoryDto>> Create(
        [FromBody] SaveCategoryRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Category name is required." });
        }

        var name = request.Name.Trim();
        var exists = await _unitOfWork.Categories.ExistsAsync(
            c => c.Name.ToLower() == name.ToLower(), cancellationToken);
        if (exists)
        {
            return Conflict(new { message = "Category with this name already exists." });
        }

        var entity = new Category
        {
            Name = name,
            Description = request.Description?.Trim(),
            IsActive = request.IsActive
        };

        await _unitOfWork.Categories.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetAll), new { id = entity.Id },
            new CategoryDto(entity.Id, entity.Name, entity.Description, entity.IsActive));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<CategoryDto>> Update(
        Guid id,
        [FromBody] SaveCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var entity = await _unitOfWork.Categories.GetByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Category name is required." });
        }

        var name = request.Name.Trim();
        var exists = await _unitOfWork.Categories.ExistsAsync(
            c => c.Id != id && c.Name.ToLower() == name.ToLower(), cancellationToken);
        if (exists)
        {
            return Conflict(new { message = "Category with this name already exists." });
        }

        entity.Name = name;
        entity.Description = request.Description?.Trim();
        entity.IsActive = request.IsActive;

        _unitOfWork.Categories.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Ok(new CategoryDto(entity.Id, entity.Name, entity.Description, entity.IsActive));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var entity = await _unitOfWork.Categories.GetByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return NotFound();
        }

        var hasProducts = await _unitOfWork.Products.ExistsAsync(p => p.CategoryId == id, cancellationToken);
        if (hasProducts)
        {
            return BadRequest(new { message = "Cannot delete category that has products." });
        }

        _unitOfWork.Categories.Remove(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
