using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using NotesManager.Abstractions.Services;
using NotesManager.Data.Models;
using NotesManager.Data.Repositories;
using NotesManager.Domain.Constants;
using NotesManager.Domain.DTO.User;
using NotesManager.Domain.Enums;
using NotesManager.Domain.Models;
using NotesManager.Domain.Models.Account;
using NotesManager.Domain.Models.Admin;
using NotesManager.Domain.Response;
using System.Security.Claims;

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
        public async Task<UserClaimsDTO?> GetUserByIdAsync(int id)
        {
            ApplicationUser? user = await userRepository.GetByIdAsync(id, true);
            if (user == null)
            {
                logger.LogInformation("User with ID {UserId} not found.", id);
                return null;
            }
            return new UserClaimsDTO
            {
                Id = user.Id,
                Email = user.Email!,
                JoinedAt = user.CreatedAt.DateTime,
                LastSignedAt = user.LastLoginAt,
                FullName = user.FullName,
                Roles = user.UserRoles.Select(r => r.Role.Name!).ToList(),
                NotesCount = await noteRepository.GetNotesCountAsync(user.Id),
                AttachmentCount = await noteRepository.GetAttachmentsCountByUserAsync(user.Id),
                Claims = user.Claims.Select(c => c.ToClaim()).ToList()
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
                Roles = user.UserRoles.Select(r => r.Role.Name!).ToList(),
                HasPassword = await userManager.HasPasswordAsync(user)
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
        public async Task<IdentityResult> ToggleClaimAsync(int userId, string ClaimType, string claimValue)
        {
            // Check the Claims must be from the Provided only
            string[] validClaimType = [ClaimNameTypes.Permission];
            string[] validClaimValue = [ClaimValues.CreateNote, ClaimValues.ExportNotes];
            if (validClaimType.Contains(ClaimType) && validClaimValue.Contains(claimValue))
            {
                logger.LogInformation("Valid ClaimType={Type} and ClaimValue={Value} Provided", ClaimType, claimValue);

                ApplicationUser? user = await userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                {
                    logger.LogInformation("User with UserId={userId} not found when toggling the claim", userId);
                    return IdentityResult.Failed(new IdentityError() { Description = "No User found with these Id" });
                }

                // Get all the claims
                IList<Claim> claims = await userManager.GetClaimsAsync(user);

                bool claimExists = (claims.Any(c => c.Type == ClaimType && c.Value == claimValue));

                if (claimExists)
                {

                    logger.LogInformation("The ClaimType={ClaimType} with ClaimValue={ClaimValue} already exists so need to remove these claim", ClaimType, claimValue);
                }
                else
                {
                    logger.LogInformation("Claims adding for the UserId={UserId}, ClaimType={ClaimType} and for Claim={ClaimValue}", user.Id, ClaimType, claimValue);
                }

                Claim claim = new Claim(ClaimType, claimValue);

                IdentityResult claimResult = claimExists ? await userManager.RemoveClaimAsync(user, claim) : await userManager.AddClaimAsync(user, claim);

                await userManager.UpdateSecurityStampAsync(user);
                return claimResult;
            }

            logger.LogInformation("Incorrect Claims provided");
            return IdentityResult.Failed(new IdentityError()
            {
                Code = "ClaimMismatch",
                Description = "Provided Claims are not valid with application"
            });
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
