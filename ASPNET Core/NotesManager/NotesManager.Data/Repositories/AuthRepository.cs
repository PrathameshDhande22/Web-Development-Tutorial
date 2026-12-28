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

        public Task<UserRefreshTokens?> GetUserSessionAsync(string hashToken, CancellationToken cancellationToken = default)
        {
            logger.LogDebug("Getting the user session from the hashed Token={Token}", hashToken);

            return dbContext.RefreshTokens
                        .Include(rt => rt.Session)
                        .Where(rt => rt.Token == hashToken && rt.ExpiresAt <= DateTimeOffset.UtcNow && rt.RevokedAt == null && rt.Session.RevokedAt == null)
                        .SingleOrDefaultAsync(cancellationToken);
        }
    }
}
