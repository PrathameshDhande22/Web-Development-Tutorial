using Microsoft.EntityFrameworkCore.Storage;
using System.Data;

namespace NotesManager.Data.Interfaces
{
    // Creating the unit of work design pattern for one method to call 
    /// <summary>Saves the changes of all repositories together in one call.</summary>
    public interface IUnitOfWork
    {
        /// <summary>
        /// Saves all pending changes to the database.
        /// </summary>
        /// <param name="cancellationToken">Cancels the save.</param>
        /// <returns>Number of rows written.</returns>
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
        public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
        public Task<IDbContextTransaction> BeginTransactionAsync(IsolationLevel isolationlevel, CancellationToken cancellationToken = default);
        public Task CommitTransactionAsync(CancellationToken cancellationToken = default);
        public Task RollbackAsync(CancellationToken cancellationToken = default);
    }
}
