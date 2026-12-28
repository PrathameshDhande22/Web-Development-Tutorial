using Microsoft.EntityFrameworkCore.Storage;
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

        public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            return dbContext.Database.BeginTransactionAsync(cancellationToken);
        }

        public Task CommitTransactionAsync(CancellationToken cancellationToken = default)
        {
            return dbContext.Database.CommitTransactionAsync(cancellationToken);
        }
    }
}
