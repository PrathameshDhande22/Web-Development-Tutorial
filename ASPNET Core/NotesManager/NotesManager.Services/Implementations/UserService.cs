using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using NotesManager.Data.Models;
using NotesManager.Data.Repositories;
using NotesManager.Domain.Constants;
using NotesManager.Domain.DTO.User;
using NotesManager.Domain.Enums;
using NotesManager.Domain.Models;
using NotesManager.Domain.Models.Account;
using NotesManager.Domain.Models.Admin;
using NotesManager.Services.Interfaces;

namespace NotesManager.Services.Implementations
{
    public class UserService : IUserService
    {
        private readonly ILogger<UserService> logger;
        private readonly UsersRepository userRepository;
        private readonly NoteRepository noteRepository;
        private readonly UserManager<ApplicationUser> userManager;
        private readonly SignInManager<ApplicationUser> signInManager;
        private readonly IAuthService authService;

        public UserService(
            ILogger<UserService> logger,
            UsersRepository usersRepository,
            NoteRepository noteRepository,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IAuthService authService
        )
        {
            this.logger = logger;
            this.userRepository = usersRepository;
            this.noteRepository = noteRepository;
            this.userManager = userManager;
            this.authService = authService;
            this.signInManager = signInManager;
        }

        /// <inheritdoc/>
        public async Task<PaginatedResponse<UserDTO>> GetUsersAsync(UserSearchQuery searchQuery)
        {
            string roleSearched = searchQuery.Roles == Roles.AnyRole
                ? string.Empty
                : Enum.GetName<Roles>(searchQuery.Roles) ?? string.Empty;
            var response = await userRepository.GetAsync(roleSearched, searchQuery.Query, searchQuery.Page);

            if (response.Data.Count == 0)
            {
                logger.LogInformation("No Users Found");
            }

            return response;
        }

        /// <inheritdoc/>
        public async Task<UserDTO?> GetUserByIdAsync(int id)
        {
            ApplicationUser? user = await userRepository.GetByIdAsync(id);
            if (user == null)
            {
                logger.LogInformation("User with ID {UserId} not found.", id);
                return null;
            }
            return new UserDTO
            {
                Id = user.Id,
                Email = user.Email!,
                JoinedAt = user.CreatedAt.DateTime,
                LastSignedAt = user.LastLoginAt,
                FullName = user.FullName,
                Roles = user.UserRoles.Select(r => r.Role.Name!).ToList(),
                NotesCount = await noteRepository.GetNotesCountAsync(user.Id),
                AttachmentCount = await noteRepository.GetAttachmentsCountByUserAsync(user.Id)
            };
        }

        /// <inheritdoc/>
        public async Task<UserDTO?> GetProfileAsync(int userid)
        {
            ApplicationUser? user = await userRepository.GetByIdAsync(userid);
            if (user == null)
            {
                logger.LogInformation("User with ID {UserId} not found.", userid);
                return null;
            }
            return new UserDTO
            {
                Id = user.Id,
                Email = user.Email!,
                JoinedAt = user.CreatedAt.DateTime,
                LastSignedAt = user.LastLoginAt,
                FullName = user.FullName,
                Roles = user.UserRoles.Select(r => r.Role.Name!).ToList()
            };
        }

        /// <inheritdoc/>
        public async Task<ServiceResult<bool>> AssignRoleToUser(int userid, AssignRole roleAssignment)
        {
            // Get the user
            ApplicationUser? user = await userManager.FindByIdAsync(userid.ToString());
            if (user == null)
            {
                logger.LogInformation("User with ID {UserId} not found.", userid);
                return ServiceResult<bool>.Fail("User Not Found");
            }

            // Check if the Provided role is valid
            if (!Enum.IsDefined(typeof(Roles), roleAssignment.Role) || roleAssignment.Role == Roles.AnyRole)
            {
                logger.LogInformation("Invalid Role Provided: {Role}", roleAssignment.Role);
                return ServiceResult<bool>.Fail("Invalid Role Provided");
            }

            // Force signout
            await authService.ForceSignOutAsync(user.Id);

            // Assign or Remove the Role based on the Flag
            if (roleAssignment.ToEnable)
            {
                IdentityResult result = await userManager.AddToRoleAsync(user, MapToRoleName(roleAssignment.Role));
                if (!result.Succeeded)
                {
                    logger.LogError("Failed to assign role {Role} to user {UserId}. Errors: {Errors}", roleAssignment.Role, userid, string.Join(", ", result.Errors.Select(e => e.Description)));
                    return ServiceResult<bool>.Error("Failed to assign role");
                }
                return ServiceResult<bool>.Ok(true, "Role Assigned Successfully");
            }
            else
            {
                IdentityResult result = await userManager.RemoveFromRoleAsync(user, MapToRoleName(roleAssignment.Role));
                if (!result.Succeeded)
                {
                    logger.LogError("Failed to remove role {Role} from user {UserId}. Errors: {Errors}", roleAssignment.Role, userid, string.Join(", ", result.Errors.Select(e => e.Description)));
                    return ServiceResult<bool>.Error("Failed to remove role");
                }
                return ServiceResult<bool>.Ok(true, "Role Removed Successfully");
            }
        }

        /// <inheritdoc/>
        public async Task<ServiceResult<bool>?> UpdateAsync(int userid, AccountUpdate accountUpdate)
        {
            if (userid != accountUpdate.Id)
            {
                logger.LogWarning("Update user id mismatch while updating the user Provided UserId={UpdateUserid} and Authenticated UserId={AuthUserid}", accountUpdate, userid);
                return ServiceResult<bool>.Fail("User id mismatch while updatign the user");
            }

            ApplicationUser? user = await userManager.FindByIdAsync(userid.ToString());
            if (user == null)
            {
                return null;
            }

            // Update the name only
            user.FullName = accountUpdate.FullName;

            IdentityResult updateResult = await userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                logger.LogInformation("Failed to update the user fullname");
                return ServiceResult<bool>.Fail("Error occured when updating the user");
            }

            await signInManager.RefreshSignInAsync(user);

            return ServiceResult<bool>.Ok(true, "User data updated successfully");
        }


        #region Private Helper Methods
        /// <summary>
        /// Maps a role to its role name.
        /// </summary>
        /// <param name="role">Admin or User.</param>
        /// <exception cref="ArgumentOutOfRangeException">For any other role.</exception>
        private string MapToRoleName(Roles role)
        {
            return role switch
            {
                Roles.Admin => RoleNames.Admin,
                Roles.User => RoleNames.User,
                _ => throw new ArgumentOutOfRangeException(nameof(role), $"Not expected role value: {role}"),
            };
        }
        #endregion
    }
}
