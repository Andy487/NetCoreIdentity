using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using NetCoreIdentity.Models;
using NetCoreIdentity.Services;
using Xunit;

namespace NetCoreIdentity.Tests
{
    public class JwtTokenServiceTests
    {
        private const string Key = "unit-test-signing-key-at-least-32-characters-long";
        private const string Issuer = "TestIssuer";
        private const string Audience = "TestAudience";

        private static JwtTokenService CreateService()
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Jwt:Key"] = Key,
                    ["Jwt:Issuer"] = Issuer,
                    ["Jwt:Audience"] = Audience
                })
                .Build();
            return new JwtTokenService(config);
        }

        private static ApplicationUser MakeUser() =>
            new ApplicationUser { Id = "user-1", UserName = "a@test.com", Email = "a@test.com" };

        private static JwtSecurityToken Read(string token) =>
            new JwtSecurityTokenHandler().ReadJwtToken(token);

        [Fact]
        public void CreateToken_ContainsUserIdEmailAndRoles()
        {
            var token = CreateService().CreateToken(MakeUser(), new List<string> { "Admin", "Emp" });
            var jwt = Read(token);

            Assert.Equal("user-1", jwt.Subject);
            Assert.Contains(jwt.Claims, c => c.Type == JwtRegisteredClaimNames.Email && c.Value == "a@test.com");
            Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.Role && c.Value == "Admin");
            Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.Role && c.Value == "Emp");
        }

        [Fact]
        public void CreateToken_UsesConfiguredIssuerAndAudience()
        {
            var jwt = Read(CreateService().CreateToken(MakeUser(), new List<string>()));

            Assert.Equal(Issuer, jwt.Issuer);
            Assert.Contains(Audience, jwt.Audiences);
        }

        [Fact]
        public void CreateToken_ExpiresInAboutThirtyMinutes()
        {
            var jwt = Read(CreateService().CreateToken(MakeUser(), new List<string>()));

            Assert.True(jwt.ValidTo > DateTime.UtcNow.AddMinutes(29));
            Assert.True(jwt.ValidTo < DateTime.UtcNow.AddMinutes(31));
        }

        [Fact]
        public void CreateToken_ValidatesWithCorrectKey_AndFailsWithWrongKey()
        {
            var token = CreateService().CreateToken(MakeUser(), new List<string>());
            var handler = new JwtSecurityTokenHandler();

            TokenValidationParameters Params(string key) => new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = Issuer,
                ValidateAudience = true,
                ValidAudience = Audience,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key))
            };

            // correct key: validation succeeds
            handler.ValidateToken(token, Params(Key), out var validated);
            Assert.NotNull(validated);

            // wrong key: the signature check must fail
            Assert.ThrowsAny<SecurityTokenException>(() =>
                handler.ValidateToken(token, Params("a-completely-different-key-of-32-plus-chars!!"), out _));
        }
    }
}