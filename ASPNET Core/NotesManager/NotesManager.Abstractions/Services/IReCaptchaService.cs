using NotesManager.Domain.Models.Auth;

namespace NotesManager.Abstractions.Services
{
    public interface IReCaptchaService
    {
        public Task<ReCaptchaVerifyResponse?> VerifyAsync(string token, string? remoteIp, CancellationToken cancellationToken = default);
    }
}
