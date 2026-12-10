namespace NotesManager.Data.Interfaces
{
    // Creating the unit of work design pattern for one method to call 
    /// <summary>Saves the changes of all repositories together in one call.</summary>
    public interface IUnitOfWork
    {
        /// <summary>
        /// Saves all pending changes to the database.
        /// </summary>
        /// <returns>Number of rows written.</returns>
        public Task<int> SaveChangesAsync();
    }
}
