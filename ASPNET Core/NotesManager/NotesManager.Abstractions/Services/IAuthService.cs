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

        public Task<ServiceResult<bool>> ResendEmailVerificationAsync(string email, CancellationToken cancellationToken = default);
        /// <summary>
        /// Signs the user in with email and password.
        /// </summary>
        /// <param name="user">Email and password.</param>
        /// <returns>Success, Failed for a wrong email or password, or NotAllowed if the email is not verified.</returns>
        public Task<SignInResult> LoginUserAsync(LoginUser user);

        public Task<ServiceResult<UserTokenResponse>?> LoginUserAsync(string email, string password, CancellationToken cancellationToken = default);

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
        /// <summary>
        /// Sends a password reset email with a reset link.
        /// </summary>
        /// <param name="email">Email of the account.</param>
        public Task<ServiceResult<bool>> ResetPasswordAsync(string email);
        /// <summary>
        /// Checks if a password reset token is valid.
        /// </summary>
        /// <param name="userId">Id of the user.</param>
        /// <param name="token">Token from the reset link.</param>
        public Task<ServiceResult<bool>> VerifyResetPasswordTokenAsync(int userId, string token);
        /// <summary>
        /// Sets a new password using the token from the reset link. Signs the user out everywhere after success.
        /// </summary>
        /// <param name="resetPassword">User id, token and the new password.</param>
        public Task<ServiceResult<bool>> ResetPasswordAsync(ResetPasswordViewModel resetPassword);

        /// <summary>
        /// Builds the redirect settings for an external login provider.
        /// </summary>
        /// <param name="Provider">Provider name, like Google.</param>
        /// <param name="ReturnUrl">Where to return after login.</param>
        public AuthenticationProperties ConfigureExternalLogin(string Provider, string ReturnUrl);
        /// <summary>
        /// Signs in with an external provider, creating the account if it does not exist.
        /// </summary>
        public Task<ServiceResult<bool>> ExternalLoginUserAsync();
        /// <summary>
        /// Checks if the user has a local password set.
        /// </summary>
        /// <param name="userId">Id of the user.</param>
        public Task<bool> UserHasPasswordAsync(int userId);
    }
}
