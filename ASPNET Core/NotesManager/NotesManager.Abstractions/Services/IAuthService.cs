using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using NotesManager.Domain.Models.Account;
using NotesManager.Domain.Models.Auth;
using NotesManager.Domain.Response;

namespace NotesManager.Abstractions.Services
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
        public Task<ServiceResult<bool>> ResetPasswordAsync(string email);
        public Task<ServiceResult<bool>> VerifyResetPasswordTokenAsync(int userId, string token);
        public Task<ServiceResult<bool>> ResetPasswordAsync(ResetPasswordViewModel resetPassword);

        public AuthenticationProperties ConfigureExternalLogin(string Provider, string ReturnUrl);
        public Task<ServiceResult<bool>> ExternalLoginUserAsync();
        public Task<bool> UserHasPasswordAsync(int userId);
    }
}
