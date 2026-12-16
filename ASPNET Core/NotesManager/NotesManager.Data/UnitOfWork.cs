using NotesManager.Data.Interfaces;

namespace NotesManager.Data
{
    // Implementing the Unit of work pattern
    public class UnitOfWork : IUnitOfWork
    {
        private readonly NoteDbContext dbContext;
        public UnitOfWork(NoteDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        // One common method to use
        /// <inheritdoc/>
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
