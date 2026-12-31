using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NotesManager.Data.Models;

namespace NotesManager.Data.Repositories
{
    public class AuthRepository
    {
        private readonly ILogger<AuthRepository> logger;
        private readonly NoteDbContext dbContext;

        public AuthRepository(ILogger<AuthRepository> logger, NoteDbContext dbContext)
        {
            this.logger = logger;
            this.dbContext = dbContext;
        }

        public async Task<UserSession> AddSessionAsync(int userId, CancellationToken cancellationToken = default)
        {
            logger.LogDebug("Creating the Session for User={Userid}", userId);

            UserSession session = new()
            {
                UserId = userId,
                Id = Guid.NewGuid(),
                CreatedAt = DateTimeOffset.UtcNow,
                // Each session will be valid for 30 days
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(30)
            };

            await dbContext.Sessions.AddAsync(session, cancellationToken);
            logger.LogDebug("Session added for Userid={Userid} for SessionId={SessionId}", userId, session.Id);
            return session;
        }

        public async Task AddRefreshTokenAsync(string tokenHash, int ExpiryDays, UserSession session, CancellationToken cancellationToken = default)
        {
            logger.LogDebug("Creating the Entity for the TokenHash={Token} for UserId={UserId}", tokenHash, session.UserId);
            UserRefreshTokens token = new()
            {
                Token = tokenHash,
                Session = session,
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(ExpiryDays),
                CreatedAt = DateTimeOffset.UtcNow
            };

            await dbContext.RefreshTokens.AddAsync(token, cancellationToken);
            logger.LogDebug("Created the Entity for the Refresh Token for UserId={Userid}", session.UserId);
        }

        public Task<UserRefreshTokens?> GetUserRefreshTokenAsync(string hashedToken, CancellationToken cancellationToken = default)
        {
            logger.LogDebug("Getting the Refresh token from the hashedToken={hashedToken}", hashedToken);

            return dbContext.RefreshTokens
                    .Include(rt => rt.Session)
                    .Where(rt => rt.Token == hashedToken)
                    .SingleOrDefaultAsync(cancellationToken);
        }

        public Task<UserRefreshTokens?> GetUserRefreshTokenAsync(int id, CancellationToken cancellationToken = default)
        {
            logger.LogDebug("Getting the refresh token for {Id}", id);
  
            return dbContext.RefreshTokens
                .AsNoTracking()
                .SingleOrDefaultAsync(rt => rt.Id == id, cancellationToken);
        }

        public Task<int> UpdateSessionLastUsed(Guid sessionId, CancellationToken cancellationToken = default)
        {
            logger.LogDebug("Updating the session id as the last used for SessionId={id}", sessionId);

            return dbContext.Sessions
                .Where(s => s.Id == sessionId && s.ExpiresAt > DateTimeOffset.UtcNow && s.RevokedAt == null)
                .ExecuteUpdateAsync(u =>
                {
                    u.SetProperty(p => p.LastUsedAt, DateTimeOffset.UtcNow);
                }, cancellationToken);
        }

        public Task<int> RevokeRefreshToken(int id, string? tokenReplace, CancellationToken cancellationToken = default)
        {
            logger.LogDebug("Revoking the Refresh token for id={id}", id);

            return dbContext.RefreshTokens
                .Where(rt => rt.Id == id && rt.RevokedAt == null)
                .ExecuteUpdateAsync(u =>
                {
                    u.SetProperty(p => p.RevokedAt, DateTimeOffset.UtcNow);
                    u.SetProperty(p => p.TokenReplacedBy, tokenReplace);
                }, cancellationToken);
        }

        public Task<int> RevokeSession(Guid sessionId, CancellationToken cancellationToken = default)
        {
            logger.LogDebug("Revoking the session for SessionId={id}", sessionId);

            return dbContext.Sessions
                .Where(s => s.Id == sessionId && s.RevokedAt == null)
                .ExecuteUpdateAsync(u =>
                {
                    u.SetProperty(p => p.RevokedAt, DateTimeOffset.UtcNow);
                }, cancellationToken);
        }
    }
}
