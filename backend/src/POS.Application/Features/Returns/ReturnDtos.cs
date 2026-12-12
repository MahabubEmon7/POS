namespace POS.Application.Features.Returns;

public record SalesReturnItemRequest(
    Guid ProductId,
    decimal Quantity);

public record CreateSalesReturnRequest(
    Guid SalesInvoiceId,
    string Reason,
    IReadOnlyList<SalesReturnItemRequest> Items);

public record SalesReturnItemDto(
    Guid ProductId,
    string ProductName,
    decimal Quantity,
    decimal RefundAmount);

public record SalesReturnDto(
    Guid Id,
    string ReturnNumber,
    Guid SalesInvoiceId,
    string InvoiceNumber,
    string Reason,
    decimal TotalRefundAmount,
    DateTime ReturnedAtUtc,
    string ProcessedByName,
    IReadOnlyList<SalesReturnItemDto> Items);
