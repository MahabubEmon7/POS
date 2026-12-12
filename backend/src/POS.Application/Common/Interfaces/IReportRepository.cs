using POS.Application.Features.Reports;

namespace POS.Application.Common.Interfaces;

public interface IReportRepository
{
    Task<DashboardSummaryDto> GetDashboardSummaryAsync(
        Guid branchId,
        int days = 30,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ZReportShiftDto>> GetZReportShiftsAsync(
        Guid branchId,
        int take = 30,
        CancellationToken cancellationToken = default);
}
