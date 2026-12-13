using NotesManager.Domain.Models.Auth;

namespace NotesManager.Services.Interfaces
{
    public interface IReCaptchaService
    {
        public Task<ReCaptchaVerifyResponse?> VerifyAsync(string token, string? remoteIp, CancellationToken cancellationToken = default);
    }
}
