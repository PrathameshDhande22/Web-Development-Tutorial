using Microsoft.EntityFrameworkCore;
using NotesManager.Domain.DTO.Admin;

namespace NotesManager.Data.Repositories
{
    public class DashboardRepository
    {
        private readonly NoteDbContext dbContext;

        public DashboardRepository(NoteDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        /// <summary>
        /// Gets the number of users, categories, notes and attachments, and the total attachment size.
        /// </summary>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public async Task<DashboardCountsDTO> GetDashboardCountsAsync(CancellationToken cancellationToken = default)
        {
            var query = await (from attachment in dbContext.NoteAttachments
                               group attachment by 1 into g
                               select new
                               {
                                   TotalSize = g.Sum(a => a.Length),
                                   Total = g.Count()
                               }).FirstOrDefaultAsync(cancellationToken);

            return new DashboardCountsDTO()
            {
                Users = await dbContext.Users.CountAsync(cancellationToken),
                Categories = await dbContext.Category.Where(c => c.DeletedAt == null).CountAsync(cancellationToken),
                Notes = await dbContext.Notes.CountAsync(cancellationToken),
                Attachments = query?.Total ?? 0,
                TotalSize = query?.TotalSize ?? 0
            };
        }
    }
}
