using System.Text.Json.Serialization;

namespace NotesManager.Domain.Models.Auth
{
    public class ReCaptchaVerifyResponse
    {
        [JsonPropertyName("success")]  // explicitly specifig the json property name for attcaching the property correctly
        public bool Success { get; set; }

        [JsonPropertyName("challenge_ts")]
        public DateTime ChallengeTimeStamp { get; set; }

        [JsonPropertyName("hostname")]
        public string HostName { get; set; } = string.Empty;

        [JsonPropertyName("error-codes")]
        public string[] ErrorCodes { get; set; } = [];

        [JsonPropertyName("action")]
        public string Action { get; set; } = string.Empty;

        [JsonPropertyName("cdata")]
        public string? CustomData { get; set; } = string.Empty;
    }
}
