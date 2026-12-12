namespace POS.Application.Features.Customers;

public record CustomerDto(
    Guid Id,
    string Name,
    string? Phone,
    string? Email,
    string? Address,
    decimal CreditLimit,
    decimal CurrentDue,
    decimal LoyaltyPoints,
    bool IsActive);

public record SaveCustomerRequest(
    string Name,
    string? Phone,
    string? Email,
    string? Address,
    decimal CreditLimit,
    bool IsActive = true);

public record CollectDueRequest(
    decimal Amount,
    string Method,
    string? Reference,
    string? Notes);

public record CustomerDuePaymentDto(
    Guid Id,
    decimal Amount,
    string Method,
    string? Reference,
    string? Notes,
    string CollectedByName,
    DateTime PaidAtUtc);

public record CustomerInvoiceSummaryDto(
    Guid InvoiceId,
    string InvoiceNumber,
    DateTime SoldAtUtc,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal DueAmount,
    int ItemCount);

public record CustomerHistoryDto(
    CustomerDto Customer,
    int TotalVisits,
    decimal TotalSpent,
    bool IsVip,
    IReadOnlyList<CustomerInvoiceSummaryDto> Invoices);
