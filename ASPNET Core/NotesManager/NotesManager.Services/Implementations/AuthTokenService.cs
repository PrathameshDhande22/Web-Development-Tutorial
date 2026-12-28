using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using NotesManager.Abstractions.Services;
using NotesManager.Data.Interfaces;
using NotesManager.Data.Models;
using NotesManager.Data.Repositories;
using NotesManager.Domain.Configurations;
using NotesManager.Domain.Constants;
using NotesManager.Domain.Models.Auth;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace NotesManager.Services.Implementations
{
    // Class for creating the token
    public class AuthTokenService : IAuthTokenService
    {
        private readonly JwtSettings jwtSettings;
        private readonly ILogger<AuthTokenService> logger;
        private readonly AuthRepository authRepository;
        private readonly IUnitOfWork _unitOfWork;

        public AuthTokenService(IOptions<JwtSettings> jwtSettingsOptions, ILogger<AuthTokenService> logger, AuthRepository authRepository, IUnitOfWork unitOfWork)
        {
            this.jwtSettings = jwtSettingsOptions.Value;
            this.logger = logger;
            this.authRepository = authRepository;
            this._unitOfWork = unitOfWork;
        }

        public async Task<UserTokenResponse> IssueToken(ApplicationUser user, IEnumerable<string> roles, IEnumerable<Claim> claims, CancellationToken cancellationToken = default)
        {
            logger.LogDebug("Issuing the Refresh and access token for the User={UserId} {Email}", user.Id, user.Email!);

            (UserSession session, string refreshToken) = await GenerateRefreshToken(user.Email!, user.Id, cancellationToken);

            string accesstoken = CreateToken(user, session, roles, claims);
            return new UserTokenResponse()
            {
                AccessToken = accesstoken,
                RefreshToken = refreshToken,
            };
        }

        public Task<UserRefreshTokens?> GetUserFromTokenHash(string refreshToken, CancellationToken cancellationToken)
        {
            logger.LogDebug("Generating the hashed token from the refresh token = {RefreshToken}", refreshToken);
            string hashedToken = HashToken(refreshToken);

            return authRepository.GetUserSessionAsync(hashedToken, cancellationToken);
        }

        private string CreateToken(ApplicationUser user, UserSession session, IEnumerable<string> roles, IEnumerable<Claim> claims)
        {
            logger.LogInformation("Creating the Jwt Access token for User={Email} at {Now}", user.Email!, DateTime.UtcNow);

            // Set the expiry minutes
            DateTime datetime = DateTime.UtcNow.AddMinutes(jwtSettings.Expiry);

            // Register all the claims
            List<Claim> jwtClaims = new List<Claim>()
            {
                new Claim(JwtRegisteredClaimNames.Name,user.Email!),
                new Claim(ClaimTypes.NameIdentifier,user.Id.ToString()),
                new Claim(ClaimNameTypes.FullName,user.FullName),
                new Claim(JwtRegisteredClaimNames.Jti,Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Sid,session.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Sub,user.Id.ToString())
            };

            jwtClaims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
            jwtClaims.AddRange(claims);

            // Create the Signing Key
            SecurityKey SigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Secret));

            SigningCredentials credentials = new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256);

            // Jwt Security token creation
            var jwtsecurity = new SecurityTokenDescriptor()
            {
                Issuer = jwtSettings.Issuer,
                Audience = jwtSettings.Audience,
                Subject = new ClaimsIdentity(jwtClaims),
                SigningCredentials = credentials,
                NotBefore = DateTime.UtcNow,
                Expires = datetime
            };

            // Token Creation using JsonWebHandler
            var jsonTokenHandler = new JsonWebTokenHandler();
            logger.LogInformation("Created the JWT Access token for User={Email}", user.Email!);

            // Creating the jwt Token
            return jsonTokenHandler.CreateToken(jwtsecurity);
        }

        private string HashToken(string Token)
        {
            logger.LogDebug("Generating the hashed Token for the Refresh Token {Token}", Token);
            byte[] tokenBytes = Encoding.UTF8.GetBytes(Token);
            byte[] hashTokenBytes = SHA256.HashData(tokenBytes);

            string hashToken = Convert.ToHexStringLower(hashTokenBytes);
            logger.LogDebug("Generated the HashToken={HashToken} for RefreshToken={RefreshToken}", hashToken, Token);
            return hashToken;
        }

        private async Task<ValueTuple<UserSession, string>> GenerateRefreshToken(string Email, int UserId, CancellationToken cancellationToken = default)
        {
            // Creating the Refresh Token
            logger.LogInformation("Generating the Refresh token for User={Email} at {Time}", Email, DateTimeOffset.UtcNow);
            byte[] randomBytes = RandomNumberGenerator.GetBytes(Email.Length);
            string refreshToken = Convert.ToBase64String(randomBytes);
            logger.LogInformation("Converted the random bytes to the base64Url for User={Email}", Email);

            // Hash the generated refresh token for matching when refreshing
            string hashedToken = HashToken(refreshToken);
            logger.LogDebug("Storing the hashToken into the Db for User={User} with HashToken={hashToken}", Email, hashedToken);

            UserSession session = await authRepository.AddSessionAsync(UserId, cancellationToken);

            await authRepository.AddRefreshTokenAsync(hashedToken, jwtSettings.RefreshExpiryDays, session, cancellationToken);
            int count = await _unitOfWork.SaveChangesAsync(cancellationToken);
            logger.LogDebug("Refresh Token Entity saved in the DB which made the changes as {Count} for UserId={UserId}", count, UserId);
            if (count > 3)
            {
                logger.LogWarning("Refresh token entity saving got unexpected saving count as {Count} which expected count as 2 only when saving for Userid={UserId}", count, UserId);
            }

            return (session, refreshToken);
        }
    }
}
