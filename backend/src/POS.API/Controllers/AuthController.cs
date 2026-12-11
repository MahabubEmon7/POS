using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.Common.Interfaces;
using POS.Application.Features.Auth;
using POS.Domain.Entities;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private static readonly TimeSpan RefreshTokenTtl = TimeSpan.FromDays(7);

    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IRedisSessionService _redisSessionService;

    public AuthController(
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        IJwtTokenService jwtTokenService,
        IRedisSessionService redisSessionService)
    {
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _redisSessionService = redisSessionService;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Identifier) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { message = "Username/Email and password are required." });
        }

        var user = await _unitOfWork.Users.GetByUsernameOrEmailAsync(request.Identifier, cancellationToken);
        if (user is null || !user.IsActive || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return Unauthorized(new { message = "Invalid credentials." });
        }

        return Ok(await IssueAuthResponseAsync(user));
    }

    [HttpPost("pin-login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> PinLogin(
        [FromBody] PinLoginRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Identifier) || string.IsNullOrWhiteSpace(request.Pin))
        {
            return BadRequest(new { message = "Username/Email and PIN are required." });
        }

        var user = await _unitOfWork.Users.GetByUsernameOrEmailAsync(request.Identifier, cancellationToken);
        if (user is null || !user.IsActive || string.IsNullOrEmpty(user.PinHash) ||
            !_passwordHasher.Verify(request.Pin, user.PinHash))
        {
            return Unauthorized(new { message = "Invalid PIN." });
        }

        return Ok(await IssueAuthResponseAsync(user));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Refresh(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var userId = await _redisSessionService.ValidateRefreshTokenAsync(request.RefreshToken);
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid or expired refresh token." });
        }

        var user = await _unitOfWork.Users.GetByIdWithDetailsAsync(userId.Value, cancellationToken);
        if (user is null || !user.IsActive)
        {
            await _redisSessionService.RevokeRefreshTokenAsync(request.RefreshToken);
            return Unauthorized(new { message = "User account is inactive." });
        }

        await _redisSessionService.RevokeRefreshTokenAsync(request.RefreshToken);
        return Ok(await IssueAuthResponseAsync(user));
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest? request)
    {
        if (!string.IsNullOrWhiteSpace(request?.RefreshToken))
        {
            await _redisSessionService.RevokeRefreshTokenAsync(request.RefreshToken);
        }

        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserProfileDto>> Me(CancellationToken cancellationToken)
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(sub, out var userId))
        {
            return Unauthorized();
        }

        var user = await _unitOfWork.Users.GetByIdWithDetailsAsync(userId, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        return Ok(MapProfile(user));
    }

    private async Task<AuthResponse> IssueAuthResponseAsync(User user)
    {
        var accessToken = _jwtTokenService.GenerateAccessToken(user, out var expiresAtUtc);
        var refreshToken = _jwtTokenService.GenerateRefreshToken();

        await _redisSessionService.StoreRefreshTokenAsync(user.Id, refreshToken, RefreshTokenTtl);

        return new AuthResponse(accessToken, refreshToken, expiresAtUtc, MapProfile(user));
    }

    private static UserProfileDto MapProfile(User user) => new(
        user.Id,
        user.FullName,
        user.Username,
        user.Email,
        user.Role.Name,
        user.BranchId,
        user.Branch.Name);
}
