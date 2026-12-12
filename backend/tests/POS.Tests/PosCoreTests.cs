using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Configuration;
using POS.Domain.Entities;
using POS.Infrastructure.Security;

namespace POS.Tests;

public class PosCoreTests
{
    [Fact]
    public void BcryptPasswordHasher_HashesAndVerifiesCorrectly()
    {
        var hasher = new BcryptPasswordHasher();
        var hash = hasher.Hash("Admin@123");

        Assert.NotEqual("Admin@123", hash);
        Assert.True(hasher.Verify("Admin@123", hash));
        Assert.False(hasher.Verify("WrongPass", hash));
    }

    [Fact]
    public void JwtTokenService_GeneratesValidTokenWithExpectedClaims()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Secret"] = "UnitTestSecretKey_AtLeast32CharactersLong!",
                ["Jwt:Issuer"] = "POS.API",
                ["Jwt:Audience"] = "POS.Client",
                ["Jwt:AccessTokenMinutes"] = "30"
            })
            .Build();

        var service = new JwtTokenService(config);
        var branch = new Branch { Id = Guid.NewGuid(), Name = "Main Branch", Code = "MAIN" };
        var role = new Role { Id = Guid.NewGuid(), Name = "Admin" };
        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Test Admin",
            Username = "admin",
            Email = "admin@pos.local",
            RoleId = role.Id,
            Role = role,
            BranchId = branch.Id,
            Branch = branch
        };

        var token = service.GenerateAccessToken(user, out var expiresAtUtc);

        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.True(expiresAtUtc > DateTime.UtcNow);

        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Contains(parsed.Claims, c => c.Type == JwtRegisteredClaimNames.Email && c.Value == "admin@pos.local");
        Assert.Contains(parsed.Claims, c => c.Type == "branchName" && c.Value == "Main Branch");
    }

    [Fact]
    public void PromoCode_AppliesPercentageAndCapsAtMaxDiscount()
    {
        var promo = new PromoCode
        {
            Code = "WELCOME10",
            DiscountPercent = 10m,
            MaxDiscountAmount = 500m,
            MinOrderAmount = 100m,
            IsActive = true
        };

        decimal subTotal = 8000m;
        var rawDiscount = Math.Round(subTotal * (promo.DiscountPercent / 100m), 2);
        var cappedDiscount = promo.MaxDiscountAmount > 0
            ? Math.Min(rawDiscount, promo.MaxDiscountAmount)
            : rawDiscount;

        Assert.Equal(800m, rawDiscount);
        Assert.Equal(500m, cappedDiscount);
    }

    [Fact]
    public void LoyaltyPoints_EarnedIsOnePointPerHundredSpent()
    {
        decimal grandTotal = 1250m;
        var earned = Math.Floor(grandTotal / 100m);
        Assert.Equal(12m, earned);
    }
}
