namespace PersonalFinanceTracker.Api.Services;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = "ChangeThisToAVeryLongSecureKeyForLocalDevelopmentOnly_12345";
    public string Issuer { get; set; } = "PersonalFinanceTracker.Api";
    public string Audience { get; set; } = "PersonalFinanceTracker.Client";
    public int AccessTokenMinutes { get; set; } = 60;
    public int RefreshTokenDays { get; set; } = 7;
}
