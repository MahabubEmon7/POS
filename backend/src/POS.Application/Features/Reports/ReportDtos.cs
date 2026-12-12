namespace POS.Application.Features.Reports;

public record DailySalesPointDto(
    DateTime Date,
    int InvoiceCount,
    decimal TotalSales);

public record MonthlySalesPointDto(
    int Year,
    int Month,
    string MonthLabel,
    int InvoiceCount,
    decimal TotalSales,
    decimal EstimatedProfit);

public record TopProductDto(
    Guid ProductId,
    string ProductName,
    string Sku,
    decimal QuantitySold,
    decimal Revenue,
    decimal CurrentStock,
    string UnitShortName);

public record DashboardSummaryDto(
    decimal TodaySales,
    int TodayInvoices,
    decimal PeriodSales,
    decimal PeriodEstimatedProfit,
    decimal PeriodReturns,
    decimal TotalCustomerDue,
    int LowStockCount,
    IReadOnlyList<DailySalesPointDto> DailySales,
    IReadOnlyList<MonthlySalesPointDto> MonthlySales,
    IReadOnlyList<TopProductDto> TopProducts);

public record ZReportShiftDto(
    Guid ShiftId,
    string CounterName,
    string CashierName,
    string Status,
    DateTime OpenedAtUtc,
    DateTime? ClosedAtUtc,
    decimal OpeningCash,
    decimal ExpectedCash,
    decimal? ClosingCash,
    decimal? CashDifference,
    int InvoiceCount,
    decimal TotalSales);
