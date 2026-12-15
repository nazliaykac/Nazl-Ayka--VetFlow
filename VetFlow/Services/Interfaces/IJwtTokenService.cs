using VetFlow.Models.DTOs;
using VetFlow.Models.Entities;

namespace VetFlow.Services.Interfaces;

public interface IJwtTokenService
{
    JwtTokenResponseDto CreateToken(ApplicationUser user, IList<string> roles);
}
