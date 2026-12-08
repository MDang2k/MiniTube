using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using MiniTube.Identity.Data;

namespace MiniTube.Identity.Auth;

/// <summary>Issues signed access tokens (JWTs).</summary>
public sealed class TokenService(SigningKey signingKey)
{
    public const string Issuer = "minitube-identity";
    public const string Audience = "minitube";
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

    private readonly JsonWebTokenHandler handler = new();

    public LoginResponse CreateToken(User user)
    {
        var now = DateTime.UtcNow;
        var expires = now + Lifetime;

        var token = handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            SigningCredentials = signingKey.Credentials,
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = user.Id.ToString(),
                [JwtRegisteredClaimNames.Name] = user.DisplayName,
                [JwtRegisteredClaimNames.Email] = user.Email!,
                [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString(),
            },
        });

        return new LoginResponse(token, expires);
    }
}
