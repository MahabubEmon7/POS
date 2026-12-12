using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.Common.Interfaces;
using POS.Application.Features.Pos;
using POS.Domain.Entities;
using POS.Domain.Enums;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ShiftsController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;

    public ShiftsController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    [HttpGet("current")]
    public async Task<ActionResult<ShiftDto>> GetCurrent(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return Unauthorized();
        }

        var shift = await _unitOfWork.Shifts.GetOpenShiftForUserAsync(userId, cancellationToken);
        if (shift is null)
        {
            return NoContent();
        }

        var cashSales = await _unitOfWork.Sales.GetNetCashSalesForShiftAsync(shift.Id, cancellationToken);
        var expected = shift.OpeningCash + cashSales;
        return Ok(MapDto(shift, expected));
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ShiftDto>>> GetRecent(
        [FromQuery] int take = 30,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(User.FindFirstValue("branchId"), out var branchId))
        {
            return Unauthorized();
        }

        var list = await _unitOfWork.Shifts.GetRecentByBranchAsync(branchId, take, cancellationToken);
        return Ok(list.Select(s => MapDto(s, s.ExpectedCash)).ToList());
    }

    [HttpPost("open")]
    public async Task<ActionResult<ShiftDto>> Open(
        [FromBody] OpenShiftRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
            !Guid.TryParse(User.FindFirstValue("branchId"), out var branchId))
        {
            return Unauthorized();
        }

        if (request.OpeningCash < 0)
        {
            return BadRequest(new { message = "Opening cash cannot be negative." });
        }

        var existing = await _unitOfWork.Shifts.GetOpenShiftForUserAsync(userId, cancellationToken);
        if (existing is not null)
        {
            return Conflict(new { message = "You already have an open shift." });
        }

        var shift = new Shift
        {
            BranchId = branchId,
            CashierUserId = userId,
            CounterName = string.IsNullOrWhiteSpace(request.CounterName) ? "Counter-1" : request.CounterName.Trim(),
            OpeningCash = request.OpeningCash,
            ExpectedCash = request.OpeningCash,
            Status = ShiftStatus.Open,
            OpenedAtUtc = DateTime.UtcNow,
            Notes = request.Notes?.Trim()
        };

        await _unitOfWork.Shifts.AddAsync(shift, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var created = await _unitOfWork.Shifts.GetByIdWithDetailsAsync(shift.Id, cancellationToken);
        return Ok(MapDto(created!, created!.OpeningCash));
    }

    [HttpPost("close")]
    public async Task<ActionResult<ShiftDto>> Close(
        [FromBody] CloseShiftRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return Unauthorized();
        }

        if (request.ClosingCash < 0)
        {
            return BadRequest(new { message = "Closing cash cannot be negative." });
        }

        var shift = await _unitOfWork.Shifts.GetOpenShiftForUserAsync(userId, cancellationToken);
        if (shift is null)
        {
            return NotFound(new { message = "No open shift found." });
        }

        var netCashSales = await _unitOfWork.Sales.GetNetCashSalesForShiftAsync(shift.Id, cancellationToken);
        shift.ExpectedCash = shift.OpeningCash + netCashSales;
        shift.ClosingCash = request.ClosingCash;
        shift.CashDifference = request.ClosingCash - shift.ExpectedCash;
        shift.Status = ShiftStatus.Closed;
        shift.ClosedAtUtc = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(request.Notes))
        {
            shift.Notes = request.Notes.Trim();
        }

        _unitOfWork.Shifts.Update(shift);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Ok(MapDto(shift, shift.ExpectedCash));
    }

    private static ShiftDto MapDto(Shift s, decimal expectedCash) => new(
        s.Id,
        s.BranchId,
        s.CounterName,
        s.CashierUser?.FullName ?? string.Empty,
        s.Status.ToString(),
        s.OpenedAtUtc,
        s.ClosedAtUtc,
        s.OpeningCash,
        expectedCash,
        s.ClosingCash,
        s.CashDifference,
        s.Notes);
}
