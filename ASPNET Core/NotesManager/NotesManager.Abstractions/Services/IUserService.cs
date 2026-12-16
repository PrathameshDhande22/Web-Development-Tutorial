using Microsoft.AspNetCore.Identity;
using NotesManager.Domain.DTO.User;
using NotesManager.Domain.Models;
using NotesManager.Domain.Models.Account;
using NotesManager.Domain.Models.Admin;
using NotesManager.Domain.Response;

namespace NotesManager.Abstractions.Services
{
    public interface IUserService
    {
        /// <summary>
        /// Gets one page of users, filtered by role and search text.
        /// </summary>
        /// <param name="searchQuery">Role, search text and page.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<PaginatedResponse<UserDTO>> GetUsersAsync(UserSearchQuery searchQuery, CancellationToken cancellationToken = default);
        /// <summary>
        /// Gets a user with their roles and their notes and attachments counts.
        /// </summary>
        /// <param name="id">Id of the user.</param>
        /// <returns>The user, or null if not found.</returns>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<UserClaimsDTO?> GetUserByIdAsync(int id, CancellationToken cancellationToken = default);
        /// <summary>
        /// Adds or removes a role for a user. The user is signed out everywhere so the change applies.
        /// </summary>
        /// <param name="userid">Id of the user.</param>
        /// <param name="roleAssignment">The role, and whether to add or remove it.</param>
        public Task<ServiceResult<bool>> AssignRoleToUser(int userid, AssignRole roleAssignment);
        /// <summary>
        /// Gets the profile of a user.
        /// </summary>
        /// <param name="userid">Id of the user.</param>
        /// <returns>The profile, or null if not found.</returns>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<UserDTO?> GetProfileAsync(int userid, CancellationToken cancellationToken = default);
        /// <summary>
        /// Updates the user's full name and refreshes their sign-in.
        /// </summary>
        /// <param name="userid">Id of the signed-in user.</param>
        /// <param name="accountUpdate">New account details.</param>
        /// <returns>The result, or null if the user is not found. It fails if the ids do not match.</returns>
        public Task<ServiceResult<bool>?> UpdateAsync(int userid, AccountUpdate accountUpdate);

        /// <summary>
        /// Adds a permission claim to the user, or removes it if already present. Only the app's permission claims are allowed.
        /// </summary>
        /// <param name="userId">Id of the user.</param>
        /// <param name="ClaimType">Type of the claim.</param>
        /// <param name="claimValue">Value of the claim.</param>
        public Task<IdentityResult> ToggleClaimAsync(int userId, string ClaimType, string claimValue);
    }
}
