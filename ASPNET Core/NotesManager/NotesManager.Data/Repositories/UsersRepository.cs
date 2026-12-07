using Microsoft.EntityFrameworkCore;
using NotesManager.Data.Models;
using NotesManager.Domain.Constants;
using NotesManager.Domain.Models;

namespace NotesManager.Data.Repositories
{
    public sealed class UsersRepository
    {
        private readonly NoteDbContext dbContext;

        public UsersRepository(NoteDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<PaginatedResponse<ApplicationUser>> GetAsync(string? role, string? searchQuery, int Page = 1)
        {
            var query = dbContext.Users
                        .AsNoTracking()
                        .AsSplitQuery()
                        .Include(u => u.UserRoles)
                            .ThenInclude(ur => ur.Role)
                        .AsQueryable();

            if (!string.IsNullOrWhiteSpace(role))
            {
                query = query.Where(u => u.UserRoles.Any(ur => ur.Role.Name == role));
            }

            if (!string.IsNullOrWhiteSpace(searchQuery))
            {
                query = query.Where(u => u.Email.Contains(searchQuery) || u.FullName.Contains(searchQuery));
            }

            PaginatedResponse<ApplicationUser> paginatedResponse = new()
            {
                CurrentPage = Page,
                TotalItems = await query.CountAsync(),
                PageSize = UserConstants.PageSize,
                Data = await query.Skip((Page - 1) * UserConstants.PageSize)
                         .Take(UserConstants.PageSize)
                         .ToListAsync()
            };

            return paginatedResponse;
        }
    }
}
