namespace POS.Application.Features.Enterprise;

public record PromoCodeDto(
    Guid Id,
    string Code,
    decimal DiscountPercent,
    decimal MaxDiscountAmount,
    decimal MinOrderAmount,
    DateTime? ExpiresAtUtc,
    bool IsActive);

public record SavePromoCodeRequest(
    string Code,
    decimal DiscountPercent,
    decimal MaxDiscountAmount,
    decimal MinOrderAmount,
    DateTime? ExpiresAtUtc,
    bool IsActive = true);

public record PromoValidationDto(
    string Code,
    decimal DiscountPercent,
    decimal DiscountAmount);

public record KitchenItemDto(
    Guid ProductId,
    string ProductName,
    decimal Quantity);

public record CreateKitchenOrderRequest(
    string TableNumber,
    string? Notes,
    IReadOnlyList<KitchenItemDto> Items);

public record KitchenOrderDto(
    Guid Id,
    string OrderNumber,
    string TableNumber,
    string Status,
    string? Notes,
    string CreatedByName,
    DateTime CreatedAtUtc,
    IReadOnlyList<KitchenItemDto> Items);

public record UpdateKitchenStatusRequest(string Status);

public record ExpiringProductDto(
    Guid Id,
    string Name,
    string Sku,
    string? BatchNumber,
    DateTime ExpiryDateUtc,
    decimal StockQuantity,
    string UnitShortName,
    int DaysRemaining);
