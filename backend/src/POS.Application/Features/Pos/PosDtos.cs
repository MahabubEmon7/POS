namespace POS.Application.Features.Pos;

public record ShiftDto(
    Guid Id,
    Guid BranchId,
    string CounterName,
    string CashierName,
    string Status,
    DateTime OpenedAtUtc,
    DateTime? ClosedAtUtc,
    decimal OpeningCash,
    decimal ExpectedCash,
    decimal? ClosingCash,
    decimal? CashDifference,
    string? Notes);

public record OpenShiftRequest(
    string CounterName,
    decimal OpeningCash,
    string? Notes);

public record CloseShiftRequest(
    decimal ClosingCash,
    string? Notes);

public record CheckoutItemRequest(
    Guid ProductId,
    decimal Quantity,
    decimal DiscountAmount = 0);

public record CheckoutPaymentRequest(
    string Method,
    decimal Amount,
    string? Reference = null);

public record CheckoutRequest(
    Guid? CustomerId,
    string? CustomerName,
    string? CustomerPhone,
    decimal DiscountAmount,
    string? PromoCode,
    decimal LoyaltyPointsToRedeem,
    string? Notes,
    IReadOnlyList<CheckoutItemRequest> Items,
    IReadOnlyList<CheckoutPaymentRequest> Payments);

public record SalesInvoiceItemDto(
    Guid ProductId,
    string ProductName,
    string Sku,
    decimal Quantity,
    decimal UnitPrice,
    decimal TaxRatePercent,
    decimal TaxAmount,
    decimal DiscountAmount,
    decimal LineTotal);

public record PaymentDto(
    string Method,
    decimal Amount,
    string? Reference);

public record SalesInvoiceDto(
    Guid Id,
    string InvoiceNumber,
    string BranchName,
    string CounterName,
    string CashierName,
    string? CustomerName,
    string? CustomerPhone,
    DateTime SoldAtUtc,
    decimal SubTotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal DueAmount,
    decimal ChangeAmount,
    string? PromoCode,
    decimal LoyaltyPointsEarned,
    decimal LoyaltyPointsRedeemed,
    string? Notes,
    IReadOnlyList<SalesInvoiceItemDto> Items,
    IReadOnlyList<PaymentDto> Payments);

public record HoldCartItemRequest(
    Guid ProductId,
    string ProductName,
    string Sku,
    string PrimaryBarcode,
    decimal UnitPrice,
    decimal TaxRatePercent,
    decimal Quantity,
    decimal DiscountAmount);

public record HoldCartRequest(
    string? Label,
    string? CustomerName,
    decimal DiscountAmount,
    IReadOnlyList<HoldCartItemRequest> Items);

public record HoldCartDto(
    string HoldId,
    string Label,
    string CashierName,
    string? CustomerName,
    decimal DiscountAmount,
    DateTime HeldAtUtc,
    IReadOnlyList<HoldCartItemRequest> Items);
