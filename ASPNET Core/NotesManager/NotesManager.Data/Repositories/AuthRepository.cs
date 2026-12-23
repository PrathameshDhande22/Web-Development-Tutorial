using Microsoft.Extensions.Logging;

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



    }
}
