using TicketingSample.Models;

namespace TicketingSample.Services;

public interface IJwtTokenService
{
    (string token, DateTime expiresAtUtc) CreateToken(ApplicationUser user, IList<string> roles);
}
