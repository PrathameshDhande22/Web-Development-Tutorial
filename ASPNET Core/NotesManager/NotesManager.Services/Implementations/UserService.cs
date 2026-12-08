using Microsoft.Extensions.Logging;
using NotesManager.Data.Repositories;
using NotesManager.Domain.DTO.User;
using NotesManager.Domain.Enums;
using NotesManager.Domain.Models;
using NotesManager.Domain.Models.Admin;
using NotesManager.Services.Interfaces;

namespace NotesManager.Services.Implementations
{
    public class UserService : IUserService
    {
        private readonly ILogger<UserService> logger;
        private readonly UsersRepository userRepository;

        public UserService(
            ILogger<UserService> logger,
            UsersRepository usersRepository
        )
        {
            this.logger = logger;
            this.userRepository = usersRepository;
        }

        public async Task<PaginatedResponse<UserDTO>> GetUsersAsync(UserSearchQuery searchQuery)
        {
            string roleSearched = searchQuery.Roles == UserRoles.AnyRole
                ? string.Empty
                : Enum.GetName<UserRoles>(searchQuery.Roles) ?? string.Empty;
            var response = await userRepository.GetAsync(roleSearched, searchQuery.Query, searchQuery.Page);

            if (response.Data.Count == 0)
            {
                logger.LogInformation("No Users Found");
            }

            return response;
        }
    }
}
