using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NetCoreIdentity.Models;
using NetCoreIdentity.Services;

namespace NetCoreIdentity.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAccountService _accountService;
        private readonly IJwtTokenService _jwtTokenService;
        private readonly UserManager<ApplicationUser> _userManager;

        public AuthController(IAccountService accountService,
                              IJwtTokenService jwtTokenService,
                              UserManager<ApplicationUser> userManager)
        {
            _accountService = accountService;
            _jwtTokenService = jwtTokenService;
            _userManager = userManager;
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] ApiLoginRequest request)
        {
            var (result, user) = await _accountService.ValidateCredentialsAsync(request.Email, request.Password);

            switch (result)
            {
                case LoginResult.Success:
                    var roles = await _userManager.GetRolesAsync(user!);
                    var token = _jwtTokenService.CreateToken(user!, roles);
                    return Ok(new { token, expiresInMinutes = 30 });

                case LoginResult.Deactivated:
                    return StatusCode(403, new { message = "Your account has been deactivated." });

                case LoginResult.LockedOut:
                    return StatusCode(423, new { message = "Account temporarily locked. Try again later." });

                default:
                    return Unauthorized(new { message = "Invalid email or password." });
            }
        }

        [HttpGet("me")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public IActionResult Me()
        {
            return Ok(new
            {
                name = User.Identity?.Name,
                email = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email"),
                roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value)
            });
        }

        [HttpGet("admin-only")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin")]
        public IActionResult AdminOnly()
        {
            return Ok(new { message = "Hello Admin. This endpoint needs the Admin role." });
        }
    }
}