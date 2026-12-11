using POS.Application.Features.Catalog;

namespace POS.Application.Common.Interfaces;

/// <summary>
/// Redis cache for fast barcode/product lookup during POS billing.
/// </summary>
public interface IProductCacheService
{
    Task<ProductDto?> GetByBarcodeAsync(string barcode);
    Task SetByBarcodeAsync(string barcode, ProductDto product);
    Task InvalidateBarcodesAsync(IEnumerable<string> barcodes);
}
