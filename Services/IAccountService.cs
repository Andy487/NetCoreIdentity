using NetCoreIdentity.Models;

namespace NetCoreIdentity.Services
{
    public interface IAccountService
    {
        Task<LoginResult> LoginAsync(string email, string password, bool rememberMe);
        Task<(LoginResult Result, ApplicationUser? User)> ValidateCredentialsAsync(string email, string password);

    }
}