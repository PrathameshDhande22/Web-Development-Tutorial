using Microsoft.AspNetCore.Identity;
using NotesManager.Domain.Models.Auth;

namespace NotesManager.Services.Interfaces
{
    public interface IAuthService
    {
        public Task<IdentityResult> RegisterAsync(RegisterUser registerUser);
        public Task<ServiceResult<bool>?> ConfirmAccountAsync(int UserId, string Token);
    }
}
