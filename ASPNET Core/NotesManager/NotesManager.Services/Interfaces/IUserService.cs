using NotesManager.Domain.DTO.User;
using NotesManager.Domain.Models;
using NotesManager.Domain.Models.Account;
using NotesManager.Domain.Models.Admin;

namespace NotesManager.Services.Interfaces
{
    public interface IUserService
    {
        public Task<PaginatedResponse<UserDTO>> GetUsersAsync(UserSearchQuery searchQuery);
        public Task<UserDTO?> GetUserByIdAsync(int id);
        public Task<ServiceResult<bool>> AssignRoleToUser(int userid, AssignRole roleAssignment);
        public Task<UserDTO?> GetProfileAsync(int userid);
        public Task<ServiceResult<bool>?> UpdateAsync(int userid, AccountUpdate accountUpdate);
    }
}
