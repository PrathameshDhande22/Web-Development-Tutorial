using Microsoft.AspNetCore.Identity;
using NotesManager.Data.Models;
using NotesManager.Domain.Models.Account;
using NotesManager.Domain.Models.Auth;

namespace NotesManager.Services.Interfaces
{
    public interface IAuthService
    {
        public Task<IdentityResult> RegisterAsync(RegisterUser registerUser);
        public Task<ServiceResult<bool>?> ConfirmAccountAsync(int UserId, string Token);
        public Task<SignInResult> LoginUserAsync(LoginUser user);
        public Task<bool> SendEmailVerificationAsync(ApplicationUser user);
        public Task<bool> SendEmailVerificationAsync(string Email);
        public Task SignOutAsync();
        public Task<bool> IsEmailAvailable(string Email);
        public Task ForceSignOutAsync(int userid);
        public Task<IdentityResult?> ChangePasswordAsync(int userid, ChangePasswordModel changePassword);

    }
}
