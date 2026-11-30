using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Configuration;
using SweetCreamAndGrill.Application.Features.Authentication;

namespace SweetCreamAndGrill.Infrastructure.Identity;

public sealed class AccessTokens(IConfiguration config)
{
    private string Required(string key) => !string.IsNullOrWhiteSpace(config[$"Jwt:{key}"]) ? config[$"Jwt:{key}"]! : throw new InvalidOperationException($"Configure Jwt:{key}.");
    private SymmetricSecurityKey SigningKey()
    {
        var bytes = Convert.FromBase64String(Required("SigningKey"));
        return bytes.Length >= 32 ? new(bytes) : throw new InvalidOperationException("Jwt:SigningKey requires at least 32 random bytes.");
    }
    public int RefreshDays => Math.Clamp(config.GetValue("Jwt:RefreshDays", 7), 1, 7);
    public TokenValidationParameters Validation() => new()
    {
        ValidateIssuerSigningKey = true, IssuerSigningKey = SigningKey(), ValidateIssuer = true, ValidIssuer = Required("Issuer"),
        ValidateAudience = true, ValidAudience = Required("Audience"), ValidateLifetime = true, RequireExpirationTime = true,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256], ClockSkew = TimeSpan.FromSeconds(Math.Clamp(config.GetValue("Jwt:ClockSkewSeconds", 15), 0, 60)), RoleClaimType = "role", NameClaimType = "sub"
    };
    internal AuthResponse Issue(UserProfileResponse profile, Guid session, DateTimeOffset now)
    {
        var expires = now.AddMinutes(Math.Clamp(config.GetValue("Jwt:AccessMinutes", 15), 1, 15));
        var claims = new List<Claim> { new("sub", profile.Id.ToString()), new("sid", session.ToString()), new("jti", Guid.NewGuid().ToString()) };
        claims.AddRange(profile.Roles.Select(r => new Claim("role", r)));
        var jwt = new JwtSecurityToken(Required("Issuer"), Required("Audience"), claims, now.UtcDateTime, expires.UtcDateTime, new SigningCredentials(SigningKey(), SecurityAlgorithms.HmacSha256));
        return new(new JwtSecurityTokenHandler().WriteToken(jwt), expires, profile);
    }
}