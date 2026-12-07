using NetCoreIdentity.Models;

namespace NetCoreIdentity.Services
{
    public interface IJwtTokenService
    {
        string CreateToken(ApplicationUser user, IList<string> roles);
    }
}