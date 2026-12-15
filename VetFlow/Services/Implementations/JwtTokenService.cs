using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using VetFlow.Data;
using VetFlow.Models.DTOs;
using VetFlow.Models.Entities;
using VetFlow.Services.Interfaces;

namespace VetFlow.Services.Implementations;

public class JwtTokenService : IJwtTokenService
{
    private readonly JwtKeyProvider _keyProvider;

    public JwtTokenService(JwtKeyProvider keyProvider)
    {
        _keyProvider = keyProvider;
    }

    public JwtTokenResponseDto CreateToken(ApplicationUser user, IList<string> roles)
    {
        var expiresAt = DateTime.UtcNow.AddHours(12);
        var primaryRole = roles.FirstOrDefault() ?? Roles.Member;

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? user.Email ?? string.Empty),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new("fullName", user.FullName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var credentials = new SigningCredentials(_keyProvider.SigningKey, SecurityAlgorithms.HmacSha256);

        var tokenDescriptor = new JwtSecurityToken(
            issuer: _keyProvider.Issuer,
            audience: _keyProvider.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        var tokenString = new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);

        return new JwtTokenResponseDto
        {
            Token = tokenString,
            ExpiresAtUtc = expiresAt,
            Email = user.Email ?? string.Empty,
            FullName = user.FullName,
            Role = primaryRole
        };
    }
}
