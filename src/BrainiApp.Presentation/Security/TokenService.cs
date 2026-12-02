using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BrainiApp.Domain.Entities;
using Microsoft.IdentityModel.Tokens;

namespace BrainiApp.Presentation.Security;

public sealed class TokenService(IConfiguration configuration)
{
    public string Create(AppUser user)
    {
        var key = configuration["Jwt:Key"] ?? throw new InvalidOperationException("Configure Jwt:Key using user-secrets or an environment variable.");
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"] ?? "BrainiApp",
            audience: configuration["Jwt:Audience"] ?? "BrainiApp.Pwa",
            claims: [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.UserName.Trim()), new Claim(ClaimTypes.Role, user.Role)],
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
