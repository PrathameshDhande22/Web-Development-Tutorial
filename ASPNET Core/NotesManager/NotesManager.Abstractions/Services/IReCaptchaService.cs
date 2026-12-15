using NotesManager.Domain.Models.Auth;

namespace NotesManager.Abstractions.Services
{
    public interface IReCaptchaService
    {
        /// <summary>
        /// Verifies a reCAPTCHA token with Google.
        /// </summary>
        /// <param name="token">Token from the reCAPTCHA widget.</param>
        /// <param name="remoteIp">IP of the user, if known.</param>
        /// <param name="cancellationToken">Cancel token.</param>
        /// <returns>Google's response, or null if the check failed.</returns>
        public Task<ReCaptchaVerifyResponse?> VerifyAsync(string token, string? remoteIp, CancellationToken cancellationToken = default);
    }
}
