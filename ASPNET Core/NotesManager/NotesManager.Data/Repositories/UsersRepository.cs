using Microsoft.EntityFrameworkCore;
using NotesManager.Data.Models;
using NotesManager.Domain.Constants;
using NotesManager.Domain.DTO.User;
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

        public async Task<PaginatedResponse<UserDTO>> GetAsync(string? role, string? searchQuery, int Page = 1)
        {
            var query = dbContext.Users
                        .AsNoTracking()
                        .AsSplitQuery()
                        .OrderByDescending(u => u.CreatedAt)
                        .Include(u => u.UserRoles)
                            .ThenInclude(ur => ur.Role)
                        .AsQueryable();

            if (!string.IsNullOrWhiteSpace(role))
            {
                query = query.Where(u => u.UserRoles.Any(ur => ur.Role.Name == role));
            }

            if (!string.IsNullOrWhiteSpace(searchQuery))
            {
                query = query.Where(u => u.Email!.Contains(searchQuery) || u.FullName.Contains(searchQuery));
            }

            PaginatedResponse<UserDTO> paginatedResponse = new()
            {
                CurrentPage = Page,
                TotalItems = await query.CountAsync(),
                PageSize = UserConstants.PageSize,
                Data = await query.Skip((Page - 1) * UserConstants.PageSize)
                         .Take(UserConstants.PageSize)
                         .Select(u => new UserDTO()
                         {
                             Id = u.Id,
                             Email = u.Email!,
                             JoinedAt = u.CreatedAt.DateTime,
                             FullName = u.FullName,
                             Roles = u.UserRoles.Select(r => r.Role.Name!).ToList(),
                             NotesCount = dbContext.Notes.Count(n => n.UserId == u.Id)
                         })
                         .ToListAsync()
            };

            return paginatedResponse;
        }

        public Task<ApplicationUser?> GetByIdAsync(int id)
        {
            return dbContext.Users
                .AsNoTracking()
                .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Id == id);
        }
    }
}
