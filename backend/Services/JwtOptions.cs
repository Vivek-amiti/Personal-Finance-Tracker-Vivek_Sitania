namespace PersonalFinanceTracker.Api.Services;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = "replace_with_a_long_random_key_for_local_dev_only_min_32_chars";
    public string Issuer { get; set; } = "PersonalFinanceTracker.Api";
    public string Audience { get; set; } = "PersonalFinanceTracker.Client";
    public int AccessTokenMinutes { get; set; } = 60;
    public int RefreshTokenDays { get; set; } = 7;
}
