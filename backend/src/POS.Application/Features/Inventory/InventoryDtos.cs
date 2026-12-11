namespace POS.Application.Features.Inventory;

public record SupplierDto(
    Guid Id,
    string Name,
    string? ContactPerson,
    string? Phone,
    string? Email,
    string? Address,
    bool IsActive);

public record SaveSupplierRequest(
    string Name,
    string? ContactPerson,
    string? Phone,
    string? Email,
    string? Address,
    bool IsActive = true);

public record PurchaseItemDto(
    Guid Id,
    Guid ProductId,
    string ProductName,
    string Sku,
    decimal Quantity,
    decimal UnitCost,
    decimal LineTotal);

public record PurchaseDto(
    Guid Id,
    string PurchaseNumber,
    Guid SupplierId,
    string SupplierName,
    DateTime PurchaseDateUtc,
    decimal SubTotal,
    decimal DiscountAmount,
    decimal TotalAmount,
    decimal PaidAmount,
    string? Notes,
    string ReceivedByName,
    IReadOnlyList<PurchaseItemDto> Items);

public record CreatePurchaseItemRequest(
    Guid ProductId,
    decimal Quantity,
    decimal UnitCost);

public record CreatePurchaseRequest(
    Guid SupplierId,
    decimal DiscountAmount,
    decimal PaidAmount,
    string? Notes,
    IReadOnlyList<CreatePurchaseItemRequest> Items);

public record StockLedgerDto(
    Guid Id,
    Guid ProductId,
    string ProductName,
    string Sku,
    string MovementType,
    decimal QuantityChange,
    decimal BalanceAfter,
    decimal UnitCost,
    string ReferenceType,
    string? ReferenceNumber,
    string? Notes,
    string CreatedByName,
    DateTime CreatedAtUtc);

public record StockAdjustmentRequest(
    Guid ProductId,
    bool IsIncrease,
    decimal Quantity,
    string Reason,
    string? Notes);

public record LowStockProductDto(
    Guid Id,
    string Name,
    string Sku,
    string PrimaryBarcode,
    string CategoryName,
    string UnitShortName,
    decimal StockQuantity,
    decimal ReorderLevel);
