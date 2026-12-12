using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.Common.Interfaces;
using POS.Application.Features.Catalog;
using POS.Domain.Entities;
using POS.Domain.Enums;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProductsController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IProductCacheService _productCache;

    public ProductsController(IUnitOfWork unitOfWork, IProductCacheService productCache)
    {
        _unitOfWork = unitOfWork;
        _productCache = productCache;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductDto>>> Search(
        [FromQuery] string? query,
        [FromQuery] Guid? categoryId,
        [FromQuery] bool activeOnly = false,
        [FromQuery] Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var effectiveBranchId = ResolveBranchId(branchId);
        var products = await _unitOfWork.Products.SearchAsync(query, categoryId, activeOnly, cancellationToken);
        var stockMap = await _unitOfWork.BranchStocks.GetBranchStockMapAsync(effectiveBranchId, cancellationToken);

        return Ok(products.Select(p =>
        {
            var bs = stockMap.GetValueOrDefault(p.Id);
            return MapDto(p, bs?.StockQuantity ?? 0m, bs?.ReorderLevel ?? p.ReorderLevel);
        }).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductDto>> GetById(
        Guid id,
        [FromQuery] Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var effectiveBranchId = ResolveBranchId(branchId);
        var product = await _unitOfWork.Products.GetByIdWithDetailsAsync(id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        var bs = await _unitOfWork.BranchStocks.GetAsync(effectiveBranchId, id, cancellationToken);
        return Ok(MapDto(product, bs?.StockQuantity ?? 0m, bs?.ReorderLevel ?? product.ReorderLevel));
    }

    [HttpGet("barcode/{barcode}")]
    public async Task<ActionResult<ProductDto>> GetByBarcode(
        string barcode,
        [FromQuery] Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(barcode))
        {
            return BadRequest(new { message = "Barcode is required." });
        }

        var effectiveBranchId = ResolveBranchId(branchId);
        var cached = await _productCache.GetByBarcodeAsync(effectiveBranchId, barcode);
        if (cached is not null)
        {
            Response.Headers["X-Cache"] = "HIT";
            return Ok(cached);
        }

        var product = await _unitOfWork.Products.GetByBarcodeAsync(barcode, cancellationToken);
        if (product is null)
        {
            return NotFound(new { message = "Product not found for this barcode." });
        }

        var bs = await _unitOfWork.BranchStocks.GetAsync(effectiveBranchId, product.Id, cancellationToken);
        var dto = MapDto(product, bs?.StockQuantity ?? 0m, bs?.ReorderLevel ?? product.ReorderLevel);
        await _productCache.SetByBarcodeAsync(effectiveBranchId, barcode, dto);
        Response.Headers["X-Cache"] = "MISS";
        return Ok(dto);
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<ProductDto>> Create(
        [FromBody] SaveProductRequest request,
        CancellationToken cancellationToken)
    {
        var validationError = await ValidateRequestAsync(request, null, cancellationToken);
        if (validationError is not null)
        {
            return validationError;
        }

        var primaryBarcode = request.PrimaryBarcode.Trim();
        var additionalBarcodes = NormalizeAdditionalBarcodes(request.AdditionalBarcodes, primaryBarcode);

        var product = new Product
        {
            Name = request.Name.Trim(),
            Sku = request.Sku.Trim(),
            PrimaryBarcode = primaryBarcode,
            Description = request.Description?.Trim(),
            CategoryId = request.CategoryId,
            UnitId = request.UnitId,
            CostPrice = request.CostPrice,
            SellingPrice = request.SellingPrice,
            TaxRatePercent = request.TaxRatePercent,
            StockQuantity = request.StockQuantity,
            ReorderLevel = request.ReorderLevel,
            BatchNumber = request.BatchNumber?.Trim(),
            ExpiryDateUtc = request.ExpiryDateUtc,
            IsActive = request.IsActive,
            Barcodes = new List<ProductBarcode>
            {
                new() { Barcode = primaryBarcode, IsPrimary = true }
            }
        };

        foreach (var extra in additionalBarcodes)
        {
            product.Barcodes.Add(new ProductBarcode { Barcode = extra, IsPrimary = false });
        }

        await _unitOfWork.Products.AddAsync(product, cancellationToken);

        var effectiveBranchId = ResolveBranchId(null);
        await _unitOfWork.BranchStocks.AddAsync(new BranchStock
        {
            BranchId = effectiveBranchId,
            ProductId = product.Id,
            StockQuantity = product.StockQuantity,
            ReorderLevel = product.ReorderLevel
        }, cancellationToken);

        if (product.StockQuantity > 0 &&
            Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            await _unitOfWork.StockLedgers.AddAsync(new StockLedger
            {
                ProductId = product.Id,
                BranchId = effectiveBranchId,
                MovementType = StockMovementType.AdjustmentIn,
                QuantityChange = product.StockQuantity,
                BalanceAfter = product.StockQuantity,
                UnitCost = product.CostPrice,
                ReferenceType = "InitialStock",
                ReferenceNumber = product.Sku,
                Notes = "Initial stock on product creation",
                CreatedByUserId = userId
            }, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var created = await _unitOfWork.Products.GetByIdWithDetailsAsync(product.Id, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = product.Id },
            MapDto(created!, product.StockQuantity, product.ReorderLevel));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<ProductDto>> Update(
        Guid id,
        [FromBody] SaveProductRequest request,
        CancellationToken cancellationToken)
    {
        var product = await _unitOfWork.Products.GetByIdWithDetailsAsync(id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        var validationError = await ValidateRequestAsync(request, id, cancellationToken);
        if (validationError is not null)
        {
            return validationError;
        }

        var oldBarcodes = product.Barcodes.Select(b => b.Barcode)
            .Append(product.PrimaryBarcode)
            .ToList();

        var primaryBarcode = request.PrimaryBarcode.Trim();
        var additionalBarcodes = NormalizeAdditionalBarcodes(request.AdditionalBarcodes, primaryBarcode);

        product.Name = request.Name.Trim();
        product.Sku = request.Sku.Trim();
        product.PrimaryBarcode = primaryBarcode;
        product.Description = request.Description?.Trim();
        product.CategoryId = request.CategoryId;
        product.UnitId = request.UnitId;
        product.CostPrice = request.CostPrice;
        product.SellingPrice = request.SellingPrice;
        product.TaxRatePercent = request.TaxRatePercent;
        product.StockQuantity = request.StockQuantity;
        product.ReorderLevel = request.ReorderLevel;
        product.BatchNumber = request.BatchNumber?.Trim();
        product.ExpiryDateUtc = request.ExpiryDateUtc;
        product.IsActive = request.IsActive;

        product.Barcodes.Clear();
        product.Barcodes.Add(new ProductBarcode { ProductId = product.Id, Barcode = primaryBarcode, IsPrimary = true });
        foreach (var extra in additionalBarcodes)
        {
            product.Barcodes.Add(new ProductBarcode { ProductId = product.Id, Barcode = extra, IsPrimary = false });
        }

        var effectiveBranchId = ResolveBranchId(null);
        var bs = await _unitOfWork.BranchStocks.GetAsync(effectiveBranchId, product.Id, cancellationToken);
        if (bs is null)
        {
            bs = new BranchStock
            {
                BranchId = effectiveBranchId,
                ProductId = product.Id,
                StockQuantity = request.StockQuantity,
                ReorderLevel = request.ReorderLevel
            };
            await _unitOfWork.BranchStocks.AddAsync(bs, cancellationToken);
        }
        else
        {
            bs.StockQuantity = request.StockQuantity;
            bs.ReorderLevel = request.ReorderLevel;
            _unitOfWork.BranchStocks.Update(bs);
        }

        _unitOfWork.Products.Update(product);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _productCache.InvalidateBarcodesAsync(
            effectiveBranchId,
            oldBarcodes.Concat(additionalBarcodes).Append(primaryBarcode));

        var updated = await _unitOfWork.Products.GetByIdWithDetailsAsync(product.Id, cancellationToken);
        return Ok(MapDto(updated!, bs.StockQuantity, bs.ReorderLevel));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var product = await _unitOfWork.Products.GetByIdWithDetailsAsync(id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        var barcodes = product.Barcodes.Select(b => b.Barcode).Append(product.PrimaryBarcode).ToList();
        _unitOfWork.Products.Remove(product);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _productCache.InvalidateBarcodesAsync(ResolveBranchId(null), barcodes);
        return NoContent();
    }

    private async Task<ActionResult?> ValidateRequestAsync(
        SaveProductRequest request,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name) ||
            string.IsNullOrWhiteSpace(request.Sku) ||
            string.IsNullOrWhiteSpace(request.PrimaryBarcode))
        {
            return BadRequest(new { message = "Name, SKU, and Primary Barcode are required." });
        }

        if (request.SellingPrice < 0 || request.CostPrice < 0)
        {
            return BadRequest(new { message = "Prices cannot be negative." });
        }

        if (await _unitOfWork.Products.SkuExistsAsync(request.Sku, excludeId, cancellationToken))
        {
            return Conflict(new { message = $"SKU '{request.Sku.Trim()}' already exists." });
        }

        var allBarcodes = NormalizeAdditionalBarcodes(request.AdditionalBarcodes, request.PrimaryBarcode.Trim())
            .Prepend(request.PrimaryBarcode.Trim());

        foreach (var code in allBarcodes)
        {
            if (await _unitOfWork.Products.BarcodeExistsAsync(code, excludeId, cancellationToken))
            {
                return Conflict(new { message = $"Barcode '{code}' already exists." });
            }
        }

        return null;
    }

    private static List<string> NormalizeAdditionalBarcodes(IEnumerable<string>? additional, string primary)
    {
        if (additional is null)
        {
            return [];
        }

        return additional
            .Where(b => !string.IsNullOrWhiteSpace(b))
            .Select(b => b.Trim())
            .Where(b => !string.Equals(b, primary, StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private Guid ResolveBranchId(Guid? requestedBranchId)
    {
        if (requestedBranchId.HasValue && User.IsInRole("SuperAdmin"))
        {
            return requestedBranchId.Value;
        }

        return Guid.TryParse(User.FindFirstValue("branchId"), out var branchId)
            ? branchId
            : Guid.Empty;
    }

    private static ProductDto MapDto(Product p, decimal stockQuantity, decimal reorderLevel) => new(
        p.Id,
        p.Name,
        p.Sku,
        p.PrimaryBarcode,
        p.Description,
        p.CategoryId,
        p.Category?.Name ?? string.Empty,
        p.UnitId,
        p.Unit?.ShortName ?? string.Empty,
        p.CostPrice,
        p.SellingPrice,
        p.TaxRatePercent,
        stockQuantity,
        reorderLevel,
        p.BatchNumber,
        p.ExpiryDateUtc,
        p.IsActive,
        p.Barcodes.Where(b => !b.IsPrimary).Select(b => b.Barcode).ToList());
}
