using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.Common.Interfaces;
using POS.Application.Features.Users;
using POS.Domain.Entities;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SuperAdmin,Admin")]
public class UsersController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;

    public UsersController(IUnitOfWork unitOfWork, IPasswordHasher passwordHasher)
    {
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
    }

    private bool IsSuperAdmin => User.IsInRole("SuperAdmin");

    private Guid CurrentBranchId =>
        Guid.TryParse(User.FindFirstValue("branchId"), out var id) ? id : Guid.Empty;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> GetAll(CancellationToken cancellationToken)
    {
        var users = IsSuperAdmin
            ? await _unitOfWork.Users.GetAllWithDetailsAsync(cancellationToken)
            : await _unitOfWork.Users.GetActiveBranchUsersAsync(CurrentBranchId, cancellationToken);

        return Ok(users.Select(MapDto).ToList());
    }

    [HttpGet("lookups")]
    public async Task<ActionResult<UserLookupsDto>> GetLookups(CancellationToken cancellationToken)
    {
        var roles = await _unitOfWork.Repository<Role>().GetAllAsync(cancellationToken);
        var branches = await _unitOfWork.Repository<Branch>().GetAllAsync(cancellationToken);

        var filteredRoles = IsSuperAdmin
            ? roles
            : roles.Where(r => !string.Equals(r.Name, "SuperAdmin", StringComparison.OrdinalIgnoreCase));

        var filteredBranches = IsSuperAdmin
            ? branches.Where(b => b.IsActive)
            : branches.Where(b => b.IsActive && b.Id == CurrentBranchId);

        return Ok(new UserLookupsDto(
            filteredRoles.OrderBy(r => r.Name).Select(r => new RoleLookupDto(r.Id, r.Name, r.Description)).ToList(),
            filteredBranches.OrderBy(b => b.Name).Select(b => new BranchLookupDto(b.Id, b.Name, b.Code)).ToList()));
    }

    [HttpPost]
    public async Task<ActionResult<UserDto>> Create(
        [FromBody] CreateUserRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.FullName) ||
            string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { message = "Full name, username, email, and password are required." });
        }

        if (request.Password.Length < 6)
        {
            return BadRequest(new { message = "Password must be at least 6 characters." });
        }

        var role = await _unitOfWork.Repository<Role>().GetByIdAsync(request.RoleId, cancellationToken);
        var branch = await _unitOfWork.Repository<Branch>().GetByIdAsync(request.BranchId, cancellationToken);
        if (role is null || branch is null)
        {
            return BadRequest(new { message = "Invalid role or branch selected." });
        }

        if (!IsSuperAdmin)
        {
            if (branch.Id != CurrentBranchId)
            {
                return Forbid();
            }

            if (string.Equals(role.Name, "SuperAdmin", StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }
        }

        var username = request.Username.Trim().ToLowerInvariant();
        var email = request.Email.Trim().ToLowerInvariant();

        if (await _unitOfWork.Users.ExistsAsync(u => u.Username.ToLower() == username, cancellationToken))
        {
            return Conflict(new { message = $"Username '{request.Username.Trim()}' is already taken." });
        }

        if (await _unitOfWork.Users.ExistsAsync(u => u.Email.ToLower() == email, cancellationToken))
        {
            return Conflict(new { message = $"Email '{request.Email.Trim()}' is already registered." });
        }

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Username = request.Username.Trim(),
            Email = request.Email.Trim(),
            PasswordHash = _passwordHasher.Hash(request.Password),
            PinHash = string.IsNullOrWhiteSpace(request.Pin) ? null : _passwordHasher.Hash(request.Pin.Trim()),
            RoleId = role.Id,
            BranchId = branch.Id,
            IsActive = request.IsActive
        };

        await _unitOfWork.Users.AddAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var created = await _unitOfWork.Users.GetByIdWithDetailsAsync(user.Id, cancellationToken);
        return CreatedAtAction(nameof(GetAll), new { id = user.Id }, MapDto(created!));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UserDto>> Update(
        Guid id,
        [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _unitOfWork.Users.GetByIdWithDetailsAsync(id, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        var targetRole = await _unitOfWork.Repository<Role>().GetByIdAsync(request.RoleId, cancellationToken);
        if (targetRole is null)
        {
            return BadRequest(new { message = "Invalid role selected." });
        }

        if (!IsSuperAdmin)
        {
            if (user.BranchId != CurrentBranchId || request.BranchId != CurrentBranchId)
            {
                return Forbid();
            }

            if (string.Equals(user.Role.Name, "SuperAdmin", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(targetRole.Name, "SuperAdmin", StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }
        }

        if (string.IsNullOrWhiteSpace(request.FullName) || string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest(new { message = "Full name and email are required." });
        }

        var email = request.Email.Trim().ToLowerInvariant();
        if (await _unitOfWork.Users.ExistsAsync(u => u.Id != id && u.Email.ToLower() == email, cancellationToken))
        {
            return Conflict(new { message = $"Email '{request.Email.Trim()}' is already registered." });
        }

        user.FullName = request.FullName.Trim();
        user.Email = request.Email.Trim();
        user.RoleId = request.RoleId;
        user.BranchId = request.BranchId;
        user.IsActive = request.IsActive;

        if (!string.IsNullOrWhiteSpace(request.NewPassword))
        {
            if (request.NewPassword.Length < 6)
            {
                return BadRequest(new { message = "New password must be at least 6 characters." });
            }
            user.PasswordHash = _passwordHasher.Hash(request.NewPassword);
        }

        if (!string.IsNullOrWhiteSpace(request.NewPin))
        {
            user.PinHash = _passwordHasher.Hash(request.NewPin.Trim());
        }

        _unitOfWork.Users.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var updated = await _unitOfWork.Users.GetByIdWithDetailsAsync(user.Id, cancellationToken);
        return Ok(MapDto(updated!));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (Guid.TryParse(currentUserId, out var selfId) && selfId == id)
        {
            return BadRequest(new { message = "You cannot delete your own active account." });
        }

        var user = await _unitOfWork.Users.GetByIdWithDetailsAsync(id, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        if (!IsSuperAdmin &&
            (user.BranchId != CurrentBranchId ||
             string.Equals(user.Role.Name, "SuperAdmin", StringComparison.OrdinalIgnoreCase)))
        {
            return Forbid();
        }

        _unitOfWork.Users.Remove(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static UserDto MapDto(User u) => new(
        u.Id,
        u.FullName,
        u.Username,
        u.Email,
        u.RoleId,
        u.Role?.Name ?? string.Empty,
        u.BranchId,
        u.Branch?.Name ?? string.Empty,
        u.IsActive,
        u.CreatedAtUtc);
}
