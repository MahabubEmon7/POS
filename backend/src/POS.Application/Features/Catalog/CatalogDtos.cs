namespace POS.Application.Features.Catalog;

public record CategoryDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive);

public record SaveCategoryRequest(
    string Name,
    string? Description,
    bool IsActive = true);

public record UnitDto(
    Guid Id,
    string Name,
    string ShortName,
    bool IsActive);

public record SaveUnitRequest(
    string Name,
    string ShortName,
    bool IsActive = true);

public record ProductDto(
    Guid Id,
    string Name,
    string Sku,
    string PrimaryBarcode,
    string? Description,
    Guid CategoryId,
    string CategoryName,
    Guid UnitId,
    string UnitShortName,
    decimal CostPrice,
    decimal SellingPrice,
    decimal TaxRatePercent,
    decimal StockQuantity,
    decimal ReorderLevel,
    string? BatchNumber,
    DateTime? ExpiryDateUtc,
    bool IsActive,
    IReadOnlyList<string> AdditionalBarcodes);

public record SaveProductRequest(
    string Name,
    string Sku,
    string PrimaryBarcode,
    string? Description,
    Guid CategoryId,
    Guid UnitId,
    decimal CostPrice,
    decimal SellingPrice,
    decimal TaxRatePercent,
    decimal StockQuantity,
    decimal ReorderLevel,
    bool IsActive = true,
    IReadOnlyList<string>? AdditionalBarcodes = null,
    string? BatchNumber = null,
    DateTime? ExpiryDateUtc = null);
