using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using NotesManager.Data.Models;
using NotesManager.Domain.Configurations;
using NotesManager.Domain.Constants;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace NotesManager.Services.Implementations
{
    // Class for creating the token
    public class AuthTokenService
    {
        private readonly JwtSettings jwtSettings;
        private readonly ILogger<AuthTokenService> logger;

        public AuthTokenService(IOptions<JwtSettings> jwtSettingsOptions, ILogger<AuthTokenService> logger)
        {
            this.jwtSettings = jwtSettingsOptions.Value;
            this.logger = logger;
        }

        public Task CreateToken(ApplicationUser user, IEnumerable<string> roles, IEnumerable<Claim> claims)
        {
            // Set the expiry minutes
            DateTime datetime = DateTime.UtcNow.AddMinutes(jwtSettings.Expiry);

            // Register all the claims
            List<Claim> jwtClaims = new()
            {
                new Claim(JwtRegisteredClaimNames.Name,user.Email!),
                new Claim(ClaimTypes.NameIdentifier,user.Id.ToString()),
                new Claim(ClaimNameTypes.FullName,user.FullName)
                new Claim(JwtRegisteredClaimNames.Jti,Guid.NewGuid().ToString()),
                roles.Select(r=>new Claim(ClaimTypes.Role,r)),
                ...claims
            };

            // Create the Signing Key
            SecurityKey SigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Secret));

            SigningCredentials credentials = new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256);

            // Jwt Security token creation
            var jwtsecurity = new JwtSecurityToken(

                issuer: jwtSettings.Issuer,
                audience: jwtSettings.Audience,
                claims: jwtClaims,
                expires: datetime,
                signingCredentials: credentials,
                notBefore: DateTime.UtcNow
            );

            // Token Creation using JsonWebHandler
            var jsonTokenHandler = new JsonWebTokenHandler();
            jsonTokenHandler.
        }
    }
}
