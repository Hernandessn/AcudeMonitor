using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace AcudeMonitor.Api.Authentication;

public sealed class TokenService
{
    private readonly JwtOptions _jwtOptions;
    private readonly SigningCredentials _signingCredentials;
    public TokenService(IOptions<JwtOptions> jwtOptions)
    {
        _jwtOptions = jwtOptions.Value;

        var securityKey = new SymmetricSecurityKey(_jwtOptions.SigningKey);

        _signingCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);
    }
    public string GenerateToken(string username, string role)
    {
        List<Claim> claims = new List<Claim>
        {
            new Claim("sub", username),
            new Claim("role", role),
            new Claim("jti", Guid.NewGuid().ToString())
        };

        var expires = DateTime.UtcNow.AddMinutes(_jwtOptions.ExpirationInMinutes);

        var token = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            expires: expires,
            signingCredentials: _signingCredentials
        );
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
