using System.ComponentModel.DataAnnotations;

namespace NotesManager.Domain.Models.Auth
{
    public class LogoutRequest
    {
        [Required(ErrorMessage = "Refresh token is required for logging out")]
        public string RefreshToken { get; set; } = string.Empty;
    }
}
