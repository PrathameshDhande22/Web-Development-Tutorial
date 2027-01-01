using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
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
using NotesManager.Domain.Enums;
using NotesManager.Domain.Models.Auth;
using NotesManager.Domain.Response;
using System.Data;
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
        private readonly UsersRepository usersRepository;
        // Injecting the memory cache for tracking the revoked session
        private readonly IMemoryCache _cache;

        public AuthTokenService(IOptions<JwtSettings> jwtSettingsOptions, ILogger<AuthTokenService> logger, AuthRepository authRepository, IUnitOfWork unitOfWork, UsersRepository usersRepository, IMemoryCache cache)
        {
            this.jwtSettings = jwtSettingsOptions.Value;
            this.logger = logger;
            this.authRepository = authRepository;
            this._unitOfWork = unitOfWork;
            this.usersRepository = usersRepository;
            this._cache = cache;
        }

        /// <inheritdoc/>
        public async Task<(UserTokenResponse, string)> IssueToken(ApplicationUser user, IEnumerable<string> roles, IEnumerable<Claim> claims, UserSession? session = null, CancellationToken cancellationToken = default)
        {
            logger.LogDebug("Issuing the Refresh and access token for the User={UserId} {Email}", user.Id, user.Email!);

            (UserSession usersession, string refreshToken, string hashedToken) = await GenerateRefreshToken(user.Email!, user.Id, session, cancellationToken);

            string accesstoken = CreateToken(user, usersession, roles, claims);
            return (new UserTokenResponse()
            {
                AccessToken = accesstoken,
                RefreshToken = refreshToken,
            }, hashedToken);
        }

        /// <inheritdoc/>
        public async Task<ServiceResult<UserTokenResponse>> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default)
        {
            logger.LogDebug("Getting the Current refresh token and session from the refreshToken={token}", refreshToken);

            string hashToken = HashToken(refreshToken);

            // Get the current refresh token from the database using the token hash
            UserRefreshTokens? token = await authRepository.GetUserRefreshTokenAsync(hashToken, cancellationToken);
            if (token == null)
            {
                logger.LogWarning("Refresh token not found for {TokenHash} either it not found or expired", hashToken);
                return ServiceResult<UserTokenResponse>.Fail("Invalid refresh token or expired token provided", ServiceStatus.ValidationError);
            }

            // Check if the token or session is still usable, the revoked token is checked after locking the session
            if (token.ExpiresAt <= DateTimeOffset.UtcNow || token.Session.RevokedAt.HasValue)
            {
                logger.LogWarning("Expired refresh token or revoked session arrived for refreshing for TokenId={TokenId} for SessionId={Id}", token.Id, token.SessionId);
                return ServiceResult<UserTokenResponse>.Fail("Refresh token expired or session expired", ServiceStatus.ValidationError);
            }

            try
            {
                // Disposing the transaction without committing it rollbacks all the changes
                await using var transaction = await _unitOfWork.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

                // Lock the session, the other requests of the same session wait here until these transaction completes
                int locked = await authRepository.UpdateSessionLastUsed(token.SessionId, cancellationToken);
                logger.LogInformation("Locked the SessionId={Id} with updated the Count={count}", token.SessionId, locked);

                if (locked == 0)
                {
                    logger.LogWarning("Failed to lock the Session={Id} either it must be expired or revoked", token.SessionId);
                    return ServiceResult<UserTokenResponse>.Fail("Refresh token expired or session expired", ServiceStatus.ValidationError);
                }

                // Get the refresh token again, as another request may have used it while we were waiting for the lock
                UserRefreshTokens? newFetchedtoken = await authRepository.GetUserRefreshTokenAsync(token.Id, cancellationToken);
                if (newFetchedtoken == null)
                {
                    logger.LogError("Earlier these Token was found but when reading in the transaction it lost for Id={Id}", token.Id);
                    return ServiceResult<UserTokenResponse>.Fail("Invalid Refresh token", ServiceStatus.ValidationError);
                }

                // Token revoked then some one replayed the same token
                if (newFetchedtoken.RevokedAt.HasValue)
                {
                    if (DateTimeOffset.UtcNow - newFetchedtoken.RevokedAt.Value < TimeSpan.FromMinutes(1))
                    {
                        logger.LogWarning("Concurrency conflict occured for the refreshing the token for TokenId={Id} which is related to SessionId={sessionId}", token.Id, token.SessionId);
                        return ServiceResult<UserTokenResponse>.Fail("Already refreshed token", ServiceStatus.Conflict);
                    }

                    // revoke the session likely an attack
                    await authRepository.RevokeSession(token.SessionId, cancellationToken);
                    await transaction.CommitAsync(cancellationToken);

                    logger.LogWarning("Already used refresh token replayed for TokenId={Id}, revoked the SessionId={sessionId}", token.Id, token.SessionId);
                    return ServiceResult<UserTokenResponse>.Fail("Invalid refresh token", ServiceStatus.ValidationError);
                }

                // The session knows its user, so load the user with the latest roles and claims
                ApplicationUser? user = await usersRepository.GetByIdAsync(token.Session.UserId, includeClaims: true, cancellationToken);
                if (user == null)
                {
                    logger.LogWarning("User={UserId} not found for the SessionId={sessionId}", token.Session.UserId, token.SessionId);
                    return ServiceResult<UserTokenResponse>.Fail("Invalid refresh token", ServiceStatus.ValidationError);
                }

                IEnumerable<string> roles = user.UserRoles.Select(ur => ur.Role.Name!);
                IEnumerable<Claim> claims = user.Claims.Select(c => c.ToClaim());

                // Issue the new tokens in the same session
                (UserTokenResponse tokenResponse, string newHashedToken) = await IssueToken(user, roles, claims, token.Session, cancellationToken);

                // Revoke the old refresh token and link it with the new one
                int revoked = await authRepository.RevokeRefreshToken(token.Id, newHashedToken, cancellationToken);
                if (revoked == 0)
                {
                    logger.LogWarning("Refresh token was already revoked for TokenId={Id}", token.Id);
                    return ServiceResult<UserTokenResponse>.Fail("Already refreshed token", ServiceStatus.Conflict);
                }

                await transaction.CommitAsync(cancellationToken);

                logger.LogInformation("Refreshed the tokens for UserId={UserId} and SessionId={sessionId}", user.Id, token.SessionId);
                return ServiceResult<UserTokenResponse>.Ok(tokenResponse, "Token refreshed successfully");
            }
            catch (DbUpdateException dbUpEx)
            {
                logger.LogError(dbUpEx, "Update exception occured when updating the refresh token");
                return ServiceResult<UserTokenResponse>.Error("Failed to refresh the token");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occurred when refreshing the refresh token, all the changes are rollbacked");
                return ServiceResult<UserTokenResponse>.Error("Failed to refresh the token");
            }
        }

        public async Task<ServiceResult<bool>> RevokeUserAsync(string refreshToken, CancellationToken cancellationToken = default)
        {
            logger.LogDebug("Logging out the user and revoking its relevant session and refresh token");

            string hashToken = HashToken(refreshToken);

            UserRefreshTokens? currentRefToken = await authRepository.GetUserRefreshTokenAsync(hashToken, cancellationToken);
            if (currentRefToken == null)
            {
                logger.LogWarning("Refresh token not found for provided Token={token} and hashedToken={token}", refreshToken, hashToken);
                return ServiceResult<bool>.Fail("User not found");
            }

            // Check for expiration and revocation and session revocation
            if (!currentRefToken.IsActive || !currentRefToken.Session.IsActive)
            {
                logger.LogWarning("Refresh token or session is already revoked for Userid={userid},RefreshToken={hashTokenId},Sessionid={sessionid}", currentRefToken.Session.UserId, currentRefToken.Id, currentRefToken.SessionId);
                return ServiceResult<bool>.Fail("Already revoked and loggedOut", ServiceStatus.ValidationError);
            }

            try
            {
                // Revoke the refresh token and session if all is good
                await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

                // Revoke the refresh token
                int noOfRowsAffected = await authRepository.RevokeRefreshToken(currentRefToken.Id, string.Empty, cancellationToken: cancellationToken);
                logger.LogInformation("Revoked the refresh token for the Userid={userid} and tokenId={tokenid} which updated the rows={count}", currentRefToken.Session.UserId, currentRefToken.Id, noOfRowsAffected);
                if (noOfRowsAffected > 1)
                {
                    logger.LogCritical("While revoking the refresh token it caused {count} no of updates", noOfRowsAffected);
                }

                // revoke the session
                int noOfRowsAffected_Session = await authRepository.RevokeSession(currentRefToken.SessionId, cancellationToken);
                logger.LogInformation("Revoked the session for the Userid={userid} and Sessionid={tokenid} which updated the rows={count}", currentRefToken.Session.UserId, currentRefToken.SessionId, noOfRowsAffected);
                if (noOfRowsAffected > 1)
                {
                    logger.LogCritical("While revoking the session it caused {count} no of updates", noOfRowsAffected);
                }

                await transaction.CommitAsync(cancellationToken);

                // Set in the memory cache for revoked tokens
                _cache.Set(CacheKeys.CreateKey(CacheKeys.RevokedSession, currentRefToken.SessionId.ToString()), true, new MemoryCacheEntryOptions()
                {
                    Size = 1,
                    AbsoluteExpiration = DateTimeOffset.UtcNow.AddMinutes(jwtSettings.Expiry)
                });

                return ServiceResult<bool>.Ok(true, "Revoked the user");
            }
            catch (DbUpdateException dbex)
            {
                logger.LogError(dbex, "Error occurred while revoking the refresh token and session for the Userid={userid}", currentRefToken.Session.UserId);
                return ServiceResult<bool>.Error("Failed to logout the user");
            }
        }

        public bool IsRevokedAsync(Guid sessionid)
        {
            string cacheKey = CacheKeys.CreateKey(CacheKeys.RevokedSession, sessionid.ToString());
            if (_cache.TryGetValue<bool>(cacheKey, out bool active))
            {
                logger.LogInformation("Fetched the key={cacheKey} from the inmemory, which is revoked", cacheKey);
                return active;
            }
            logger.LogDebug("Cache entry not found for Sessionid={sessionid}", sessionid);
            return false;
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

        private async Task<ValueTuple<UserSession, string, string>> GenerateRefreshToken(string Email, int UserId, UserSession? session = null, CancellationToken cancellationToken = default)
        {
            // Creating the Refresh Token
            logger.LogInformation("Generating the Refresh token for User={Email} at {Time}", Email, DateTimeOffset.UtcNow);
            byte[] randomBytes = RandomNumberGenerator.GetBytes(64);
            string refreshToken = Convert.ToBase64String(randomBytes);
            logger.LogInformation("Converted the random bytes to the base64Url for User={Email}", Email);

            // Hash the generated refresh token for matching when refreshing
            string hashedToken = HashToken(refreshToken);
            logger.LogDebug("Storing the hashToken into the Db for User={User} with HashToken={hashToken}", Email, hashedToken);

            // Create the session only for the new login, refreshing uses the existing one
            if (session == null)
            {
                logger.LogInformation("Generating the new session for generating the refresh token");
                session = await authRepository.AddSessionAsync(UserId, cancellationToken);
            }

            logger.LogInformation("Assigned the session Id={Id} for the newly generating the refresh token", session.Id);
            await authRepository.AddRefreshTokenAsync(hashedToken, jwtSettings.RefreshExpiryDays, session, cancellationToken);

            int count = await _unitOfWork.SaveChangesAsync(cancellationToken);
            logger.LogDebug("Refresh Token Entity saved in the DB which made the changes as {Count} for UserId={UserId}", count, UserId);
            if (count > 3)
            {
                logger.LogWarning("Refresh token entity saving got unexpected saving count as {Count} which expected count as 2 only when saving for Userid={UserId}", count, UserId);
            }

            return (session, refreshToken, hashedToken);
        }
    }
}
