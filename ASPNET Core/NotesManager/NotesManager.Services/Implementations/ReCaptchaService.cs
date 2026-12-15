using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NotesManager.Abstractions.Services;
using NotesManager.Domain.Configurations;
using NotesManager.Domain.Models.Auth;
using System.Net.Http.Json;

namespace NotesManager.Services.Implementations
{
    // Service for calling the external api endpoint
    public sealed class ReCaptchaService : IReCaptchaService
    {
        // Injecting the HttpClient
        private readonly HttpClient _httpClient;
        private readonly ReCaptchaSettings reCaptchaSettings;
        private readonly ILogger<ReCaptchaService> _logger;

        public ReCaptchaService(HttpClient httpClient, IOptionsMonitor<ReCaptchaSettings> reCaptchaSettings, ILogger<ReCaptchaService> logger)
        {
            this._httpClient = httpClient;
            this.reCaptchaSettings = reCaptchaSettings.CurrentValue;
            this._logger = logger;
        }

        public async Task<ReCaptchaVerifyResponse?> VerifyAsync(string token, string? remoteIp, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Verifying the ReCaptcha Token");

            // Building the formdata
            var formdata = new Dictionary<string, string>()
            {
                {"secret",reCaptchaSettings.SecretKey },
                {"response",token },
                {"remoteip",remoteIp??string.Empty }
            };

            _logger.LogInformation("Sending the API Request to the ReCaptcha Token");

            using var FormContent = new FormUrlEncodedContent(formdata);

            // Post the api
            using HttpResponseMessage response = await _httpClient.PostAsync("v0/siteverify", FormContent, cancellationToken);

            _logger.LogInformation("Sent the API Request and got the response as the StatusCode={StatusCode}", response.StatusCode);

            // Throws an exception
            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<ReCaptchaVerifyResponse>(cancellationToken);
        }
    }
}
