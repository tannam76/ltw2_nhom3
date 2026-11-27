using System.Security.Cryptography;
using System.Text;

namespace CourseManagement.Services;

public static class JwtOptionsHelper
{
    private static readonly string EphemeralDevKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

    public static string ResolveSigningKey(IConfiguration config, IHostEnvironment env)
    {
        var configured = config["Jwt:Key"] ?? config["JwtSettings:SecretKey"];
        if (!string.IsNullOrWhiteSpace(configured) && configured.Length >= 32)
        {
            return configured;
        }

        if (env.IsDevelopment())
        {
            return EphemeralDevKey;
        }

        throw new InvalidOperationException(
            "Jwt:Key is not configured or shorter than 32 characters. Set Jwt__Key via environment variables or secret store.");
    }

    public static string ResolveIssuer(IConfiguration config)
        => config["Jwt:Issuer"] ?? config["JwtSettings:Issuer"] ?? "CourseManagementAPI";

    public static string ResolveAudience(IConfiguration config)
        => config["Jwt:Audience"] ?? config["JwtSettings:Audience"] ?? "CourseManagementClient";

    public static int ResolveAccessTokenMinutes(IConfiguration config)
    {
        if (int.TryParse(config["Jwt:AccessTokenMinutes"], out var mins) && mins > 0)
            return mins;
        if (int.TryParse(config["Jwt:DurationInHours"], out var hours) && hours > 0)
            return hours * 60;
        return 30;
    }

    public static int ResolveRefreshTokenDays(IConfiguration config)
        => int.TryParse(config["Jwt:RefreshTokenDays"], out var days) && days > 0 ? days : 7;

    public static string HashToken(string rawToken)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(bytes);
    }
}
