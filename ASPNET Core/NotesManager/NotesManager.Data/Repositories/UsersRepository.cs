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

        /// <summary>
        /// Gets one page of users, newest first, with their roles and notes count.
        /// </summary>
        /// <param name="role">Role name to filter by. Empty means all roles.</param>
        /// <param name="searchQuery">Text to find in the email or full name.</param>
        /// <param name="Page">Page number, starting from 1.</param>
        /// <param name="PageSize">Number of users on one page.</param>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public async Task<PaginatedResponse<UserDTO>> GetAsync(string? role, string? searchQuery, int Page = 1, int PageSize = UserConstants.PageSize, CancellationToken cancellationToken = default)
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
                TotalItems = await query.CountAsync(cancellationToken),
                PageSize = PageSize,
                Data = await query.Skip((Page - 1) * PageSize)
                         .Take(PageSize)
                         .Select(u => new UserDTO()
                         {
                             Id = u.Id,
                             Email = u.Email!,
                             JoinedAt = u.CreatedAt.DateTime,
                             FullName = u.FullName,
                             Roles = u.UserRoles.Select(r => r.Role.Name!).ToList(),
                             NotesCount = dbContext.Notes.Count(n => n.UserId == u.Id)
                         })
                         .ToListAsync(cancellationToken)
            };

            return paginatedResponse;
        }

        /// <summary>
        /// Gets a user by id with their roles.
        /// </summary>
        /// <param name="id">Id of the user.</param>
        /// <returns>The user, or null if not found.</returns>
        /// <param name="includeClaims">Also load the user's claims.</param>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public Task<ApplicationUser?> GetByIdAsync(int id, bool includeClaims = false, CancellationToken cancellationToken = default)
        {
            var query = dbContext.Users
                .AsNoTracking();

            if (includeClaims)
            {
                query = query.Include(u => u.Claims);
            }

            return query.Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                    .SingleOrDefaultAsync(u => u.Id == id, cancellationToken);
        }
    }
}
