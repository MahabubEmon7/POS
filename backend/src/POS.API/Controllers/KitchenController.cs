using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.Common.Interfaces;
using POS.Application.Features.Enterprise;
using POS.Domain.Entities;
using POS.Domain.Enums;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class KitchenController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;

    public KitchenController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    [HttpGet("orders")]
    public async Task<ActionResult<IReadOnlyList<KitchenOrderDto>>> GetActiveOrders(
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("branchId"), out var branchId))
        {
            return Unauthorized();
        }

        var orders = await _unitOfWork.Repository<KitchenOrder>().FindAsync(
            k => k.BranchId == branchId && k.Status != KitchenOrderStatus.Served,
            cancellationToken);

        return Ok(orders
            .OrderBy(k => k.CreatedAtUtc)
            .Select(MapDto)
            .ToList());
    }

    [HttpPost("orders")]
    public async Task<ActionResult<KitchenOrderDto>> CreateOrder(
        [FromBody] CreateKitchenOrderRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Items is null || request.Items.Count == 0)
        {
            return BadRequest(new { message = "At least one item is required for KOT." });
        }

        if (!Guid.TryParse(User.FindFirstValue("branchId"), out var branchId))
        {
            return Unauthorized();
        }

        var order = new KitchenOrder
        {
            OrderNumber = $"KOT-{DateTime.UtcNow:HHmmss}-{Random.Shared.Next(10, 99)}",
            BranchId = branchId,
            TableNumber = string.IsNullOrWhiteSpace(request.TableNumber) ? "Takeaway" : request.TableNumber.Trim(),
            Status = KitchenOrderStatus.Pending,
            Notes = request.Notes?.Trim(),
            CreatedByName = User.FindFirstValue(ClaimTypes.Name) ?? "Cashier",
            ItemsJson = JsonSerializer.Serialize(request.Items)
        };

        await _unitOfWork.Repository<KitchenOrder>().AddAsync(order, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Ok(MapDto(order));
    }

    [HttpPatch("orders/{id:guid}/status")]
    public async Task<ActionResult<KitchenOrderDto>> UpdateStatus(
        Guid id,
        [FromBody] UpdateKitchenStatusRequest request,
        CancellationToken cancellationToken)
    {
        var order = await _unitOfWork.Repository<KitchenOrder>().GetByIdAsync(id, cancellationToken);
        if (order is null)
        {
            return NotFound();
        }

        if (!Enum.TryParse<KitchenOrderStatus>(request.Status, ignoreCase: true, out var status))
        {
            return BadRequest(new { message = "Invalid status." });
        }

        order.Status = status;
        _unitOfWork.Repository<KitchenOrder>().Update(order);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Ok(MapDto(order));
    }

    private static KitchenOrderDto MapDto(KitchenOrder k)
    {
        var items = JsonSerializer.Deserialize<List<KitchenItemDto>>(k.ItemsJson) ?? [];
        return new KitchenOrderDto(
            k.Id,
            k.OrderNumber,
            k.TableNumber,
            k.Status.ToString(),
            k.Notes,
            k.CreatedByName,
            k.CreatedAtUtc,
            items);
    }
}
