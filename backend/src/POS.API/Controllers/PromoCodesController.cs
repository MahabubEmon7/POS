using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.Common.Interfaces;
using POS.Application.Features.Enterprise;
using POS.Domain.Entities;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PromoCodesController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;

    public PromoCodesController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PromoCodeDto>>> GetAll(CancellationToken cancellationToken)
    {
        var list = await _unitOfWork.Repository<PromoCode>().GetAllAsync(cancellationToken);
        return Ok(list.OrderBy(p => p.Code)
            .Select(p => new PromoCodeDto(
                p.Id, p.Code, p.DiscountPercent, p.MaxDiscountAmount, p.MinOrderAmount, p.ExpiresAtUtc, p.IsActive))
            .ToList());
    }

    [HttpGet("validate")]
    public async Task<ActionResult<PromoValidationDto>> Validate(
        [FromQuery] string code,
        [FromQuery] decimal subTotal,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return BadRequest(new { message = "Promo code is required." });
        }

        var norm = code.Trim().ToUpperInvariant();
        var promo = await _unitOfWork.Repository<PromoCode>().FirstOrDefaultAsync(
            p => p.Code.ToUpper() == norm && p.IsActive, cancellationToken);

        if (promo is null || (promo.ExpiresAtUtc.HasValue && promo.ExpiresAtUtc.Value < DateTime.UtcNow))
        {
            return NotFound(new { message = "Invalid or expired promo code." });
        }

        if (subTotal < promo.MinOrderAmount)
        {
            return BadRequest(new { message = $"Minimum order {promo.MinOrderAmount:0.00} required." });
        }

        var discount = Math.Round(subTotal * (promo.DiscountPercent / 100m), 2);
        if (promo.MaxDiscountAmount > 0)
        {
            discount = Math.Min(discount, promo.MaxDiscountAmount);
        }

        return Ok(new PromoValidationDto(promo.Code, promo.DiscountPercent, discount));
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<PromoCodeDto>> Create(
        [FromBody] SavePromoCodeRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Code) || request.DiscountPercent <= 0)
        {
            return BadRequest(new { message = "Code and positive discount % are required." });
        }

        var norm = request.Code.Trim().ToUpperInvariant();
        var exists = await _unitOfWork.Repository<PromoCode>().ExistsAsync(
            p => p.Code.ToUpper() == norm, cancellationToken);
        if (exists)
        {
            return Conflict(new { message = $"Promo code '{norm}' already exists." });
        }

        var entity = new PromoCode
        {
            Code = norm,
            DiscountPercent = request.DiscountPercent,
            MaxDiscountAmount = Math.Max(0, request.MaxDiscountAmount),
            MinOrderAmount = Math.Max(0, request.MinOrderAmount),
            ExpiresAtUtc = request.ExpiresAtUtc,
            IsActive = request.IsActive
        };

        await _unitOfWork.Repository<PromoCode>().AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Ok(new PromoCodeDto(
            entity.Id, entity.Code, entity.DiscountPercent, entity.MaxDiscountAmount,
            entity.MinOrderAmount, entity.ExpiresAtUtc, entity.IsActive));
    }
}
