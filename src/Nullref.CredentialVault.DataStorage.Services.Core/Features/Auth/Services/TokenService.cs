using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Services;

public interface ITokenService
{
    (string AccessToken, DateTime ExpiresAtUtc) Create(Guid userId, string email, string role);
}

/// <summary>
/// Issues locally-signed JWTs — no third-party identity provider is involved. Tokens are verified
/// on every request by the JwtBearer middleware in <c>Nullref.CredentialVault.WebsiteApi.Startup</c>
/// using the same <see cref="JwtSettings"/>. <c>AuthService</c> calls this to mint the bearer token the caller presents on
/// <c>[Authorize]</c> actions.
/// </summary>
/// <remarks>
/// The token carries exactly one <c>ClaimTypes.Role</c> claim (see <see cref="Utilities.AuthRoles"/>), which the middleware maps straight onto
/// <c>[Authorize(Roles = ...)]</c>. It carries no seat role and no permissions: every service
/// re-derives those from the user id, so a stale token can never carry stale authority.
/// </remarks>
[ScopedLifetime]
public class TokenService : ITokenService
{
    private readonly JwtSettings _settings;

    public TokenService(JwtSettings settings)
    {
        _settings = settings.ThrowIfArgumentNull();
    }

    public (string AccessToken, DateTime ExpiresAtUtc) Create(Guid userId, string email, string role)
    {
        var expiresAtUtc = DateTime.UtcNow.AddDays(_settings.ExpirationDays <= 0 ? 30 : _settings.ExpirationDays);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.Role, role),
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            expires: expiresAtUtc,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAtUtc);
    }
}
