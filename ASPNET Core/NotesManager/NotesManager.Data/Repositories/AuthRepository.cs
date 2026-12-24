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

        public async Task AddRefreshTokenAsync(string tokenHash, int UserId, int ExpiryDays, CancellationToken cancellationToken = default)
        {
            logger.LogInformation("Creating the Entity for the TokenHash={Token} for UserId={UserId}", tokenHash, UserId);
            UserRefreshTokens token = new()
            {
                Token = tokenHash,
                UserId = UserId,
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(ExpiryDays),
                CreatedAt = DateTimeOffset.UtcNow
            };

            await dbContext.RefreshTokens.AddAsync(token, cancellationToken);
            logger.LogInformation("Created the Entity for the Refresh Token for UserId={Userid}", UserId);
        }
    }
}
