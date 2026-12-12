using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.Common.Interfaces;
using POS.Application.Features.Reports;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly IReportRepository _reportRepository;

    public ReportsController(IReportRepository reportRepository)
    {
        _reportRepository = reportRepository;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary(
        [FromQuery] int days = 30,
        [FromQuery] Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var effectiveBranchId = ResolveBranchId(branchId);
        if (effectiveBranchId == Guid.Empty)
        {
            return Unauthorized();
        }

        return Ok(await _reportRepository.GetDashboardSummaryAsync(effectiveBranchId, days, cancellationToken));
    }

    [HttpGet("z-report")]
    public async Task<ActionResult<IReadOnlyList<ZReportShiftDto>>> GetZReport(
        [FromQuery] int take = 30,
        [FromQuery] Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var effectiveBranchId = ResolveBranchId(branchId);
        if (effectiveBranchId == Guid.Empty)
        {
            return Unauthorized();
        }

        return Ok(await _reportRepository.GetZReportShiftsAsync(effectiveBranchId, take, cancellationToken));
    }

    private Guid ResolveBranchId(Guid? requestedBranchId)
    {
        if (requestedBranchId.HasValue && User.IsInRole("SuperAdmin"))
        {
            return requestedBranchId.Value;
        }

        return Guid.TryParse(User.FindFirstValue("branchId"), out var branchId)
            ? branchId
            : Guid.Empty;
    }
}
