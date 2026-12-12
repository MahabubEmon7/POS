using POS.Application.Features.Catalog;

namespace POS.Application.Common.Interfaces;

/// <summary>
/// Redis cache for fast branch-scoped barcode/product lookup during POS billing.
/// </summary>
public interface IProductCacheService
{
    Task<ProductDto?> GetByBarcodeAsync(Guid branchId, string barcode);
    Task SetByBarcodeAsync(Guid branchId, string barcode, ProductDto product);
    Task InvalidateBarcodesAsync(Guid branchId, IEnumerable<string> barcodes);
}
