using NotesManager.Domain.DTO.User;

namespace NotesManager.Domain.Models.Admin
{
    public class UserListViewModel
    {
        public PaginatedResponse<UserDTO> Users { get; set; } = new();
        public UserSearchQuery SearchQuery { get; set; } = new();
    }
}
