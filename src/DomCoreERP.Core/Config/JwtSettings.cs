namespace DomCoreERP.Core.Config;


public class JwtSettings
{
    public string IssuerIP { get; set; } = null!;
    public string AudienceIP { get; set; } = null!;
    public string SecretKey { get; set; } = null!;
    public double DurationInMinutes { get; set; } = 30;
    public int RefreshTokenDays { get; set; } = 7;
}