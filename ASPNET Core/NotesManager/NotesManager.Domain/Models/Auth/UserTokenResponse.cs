namespace NotesManager.Domain.Models.Auth
{
    public class UserTokenResponse
    {
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
    }
}
