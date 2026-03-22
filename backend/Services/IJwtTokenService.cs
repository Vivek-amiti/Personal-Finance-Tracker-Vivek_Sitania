using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.Services;

public interface IJwtTokenService
{
    string GenerateAccessToken(User user, out DateTime expiresAtUtc);
    string GenerateRefreshToken();
    DateTime GetRefreshTokenExpiryUtc();
}
