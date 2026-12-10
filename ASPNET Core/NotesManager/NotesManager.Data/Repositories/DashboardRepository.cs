using Microsoft.EntityFrameworkCore;
using NotesManager.Domain.DTO.Admin;
using System;
using System.Collections.Generic;
using System.Text;

namespace NotesManager.Data.Repositories
{
    public class DashboardRepository
    {
        private readonly NoteDbContext dbContext;

        public DashboardRepository(NoteDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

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
