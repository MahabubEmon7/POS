using Microsoft.EntityFrameworkCore;
using POS.Application.Common.Interfaces;
using POS.Domain.Entities;

namespace POS.Infrastructure.Persistence.Repositories;

public class ProductRepository : GenericRepository<Product>, IProductRepository
{
    public ProductRepository(PosDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Product>> SearchAsync(
        string? query,
        Guid? categoryId,
        bool activeOnly = false,
        CancellationToken cancellationToken = default)
    {
        var q = DbSet
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Unit)
            .Include(p => p.Barcodes)
            .Where(p => !p.IsDeleted);

        if (activeOnly)
        {
            q = q.Where(p => p.IsActive);
        }

        if (categoryId.HasValue)
        {
            q = q.Where(p => p.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim().ToLower();
            q = q.Where(p =>
                p.Name.ToLower().Contains(term) ||
                p.Sku.ToLower().Contains(term) ||
                p.PrimaryBarcode.ToLower().Contains(term) ||
                p.Barcodes.Any(b => b.Barcode.ToLower().Contains(term)));
        }

        return await q
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Product?> GetByIdWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(p => p.Category)
            .Include(p => p.Unit)
            .Include(p => p.Barcodes)
            .Where(p => !p.IsDeleted)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<Product?> GetByBarcodeAsync(
        string barcode,
        CancellationToken cancellationToken = default)
    {
        var normalized = barcode.Trim();
        return await DbSet
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Unit)
            .Include(p => p.Barcodes)
            .Where(p => !p.IsDeleted && p.IsActive)
            .FirstOrDefaultAsync(
                p => p.PrimaryBarcode == normalized || p.Barcodes.Any(b => b.Barcode == normalized),
                cancellationToken);
    }

    public async Task<bool> SkuExistsAsync(
        string sku,
        Guid? excludeProductId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = sku.Trim().ToLower();
        return await DbSet
            .AsNoTracking()
            .Where(p => !p.IsDeleted && (!excludeProductId.HasValue || p.Id != excludeProductId.Value))
            .AnyAsync(p => p.Sku.ToLower() == normalized, cancellationToken);
    }

    public async Task<bool> BarcodeExistsAsync(
        string barcode,
        Guid? excludeProductId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = barcode.Trim();
        return await DbSet
            .AsNoTracking()
            .Where(p => !p.IsDeleted && (!excludeProductId.HasValue || p.Id != excludeProductId.Value))
            .AnyAsync(
                p => p.PrimaryBarcode == normalized || p.Barcodes.Any(b => b.Barcode == normalized),
                cancellationToken);
    }
}
