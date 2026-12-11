using POS.Domain.Entities;

namespace POS.Application.Common.Interfaces;

public interface IProductRepository : IGenericRepository<Product>
{
    Task<IReadOnlyList<Product>> SearchAsync(
        string? query,
        Guid? categoryId,
        bool activeOnly = false,
        CancellationToken cancellationToken = default);

    Task<Product?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Product?> GetByBarcodeAsync(string barcode, CancellationToken cancellationToken = default);
    Task<bool> SkuExistsAsync(string sku, Guid? excludeProductId = null, CancellationToken cancellationToken = default);
    Task<bool> BarcodeExistsAsync(string barcode, Guid? excludeProductId = null, CancellationToken cancellationToken = default);
}
