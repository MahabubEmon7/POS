using POS.Domain.Entities;

namespace POS.Application.Common.Interfaces;

public interface IJwtTokenService
{
    string GenerateAccessToken(User user, out DateTime expiresAtUtc);
    string GenerateRefreshToken();
}
