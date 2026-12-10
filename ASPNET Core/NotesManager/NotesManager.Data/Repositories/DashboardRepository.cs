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
        public async Task<DashboardCountsDTO> GetDashboardCountsAsync()
        {
            var query = await (from attachment in dbContext.NoteAttachments
                               group attachment by 1 into g
                               select new
                               {
                                   TotalSize = g.Sum(a => a.Length),
                                   Total = g.Count()
                               }).FirstOrDefaultAsync();

            return new DashboardCountsDTO()
            {
                Users = await dbContext.Users.CountAsync(),
                Categories = await dbContext.Category.Where(c => c.DeletedAt == null).CountAsync(),
                Notes = await dbContext.Notes.CountAsync(),
                Attachments = query?.Total ?? 0,
                TotalSize = query?.TotalSize ?? 0
            };
        }
    }
}
