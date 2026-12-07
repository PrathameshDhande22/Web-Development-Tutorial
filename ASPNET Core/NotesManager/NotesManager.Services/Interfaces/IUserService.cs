using NotesManager.Domain.DTO.User;
using NotesManager.Domain.Models;
using NotesManager.Domain.Models.Admin;

namespace NotesManager.Services.Interfaces
{
    public interface IUserService
    {
        public Task<PaginatedResponse<UserDTO>> GetUsersAsync(UserSearchQuery searchQuery);
    }
}
