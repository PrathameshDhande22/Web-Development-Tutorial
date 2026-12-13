using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using NotesManager.Data.Models;
using NotesManager.Domain.Models.Account;
using NotesManager.Domain.Models.Auth;

namespace NotesManager.Services.Interfaces
{
    public interface IAuthService
    {
        /// <summary>
        /// Creates a new account, gives it the User role and sends the verification email.
        /// </summary>
        /// <param name="registerUser">Details of the new user.</param>
        /// <returns>The result. It fails if the email is already used.</returns>
        public Task<IdentityResult> RegisterAsync(RegisterUser registerUser);
        /// <summary>
        /// Verifies the user's email with the token from the email link.
        /// </summary>
        /// <param name="UserId">Id of the user.</param>
        /// <param name="Token">Token from the verification link.</param>
        /// <returns>The result, or null if the user is not found.</returns>
        public Task<ServiceResult<bool>?> ConfirmAccountAsync(int UserId, string Token);
        /// <summary>
        /// Signs the user in with email and password.
        /// </summary>
        /// <param name="user">Email and password.</param>
        /// <returns>Success, Failed for a wrong email or password, or NotAllowed if the email is not verified.</returns>
        public Task<SignInResult> LoginUserAsync(LoginUser user);
        /// <summary>
        /// Sends the email verification link to the user.
        /// </summary>
        /// <param name="user">User to send the link to.</param>
        /// <returns>Always true.</returns>
        public Task<bool> SendEmailVerificationAsync(ApplicationUser user);
        /// <summary>
        /// Finds the user by email and sends the verification link.
        /// </summary>
        /// <param name="Email">Email of the user.</param>
        /// <returns>false if no user has this email, otherwise true.</returns>
        public Task<bool> SendEmailVerificationAsync(string Email);
        /// <summary>Signs the current user out.</summary>
        public Task SignOutAsync();
        /// <summary>
        /// Checks that no account uses this email yet.
        /// </summary>
        /// <param name="Email">Email to check.</param>
        /// <returns>true if the email is free.</returns>
        public Task<bool> IsEmailAvailable(string Email);
        /// <summary>
        /// Signs the user out on all devices by changing their security stamp.
        /// </summary>
        /// <param name="userid">Id of the user.</param>
        public Task ForceSignOutAsync(int userid);
        /// <summary>
        /// Changes the user's password. The new password must match the confirm password and differ from the current one.
        /// </summary>
        /// <param name="userid">Id of the user.</param>
        /// <param name="changePassword">Current, new and confirm passwords.</param>
        /// <returns>The result, or null if the user is not found.</returns>
        public Task<IdentityResult?> ChangePasswordAsync(int userid, ChangePasswordModel changePassword);

        public AuthenticationProperties ConfigureExternalLogin(string Provider, string ReturnUrl);
        public Task<ServiceResult<bool>> ExternalLoginUserAsync();
    }
}
