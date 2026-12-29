using System.ComponentModel.DataAnnotations;

namespace NotesManager.Domain.Models.Auth
{
    public class RefreshTokenRequest
    {
        [Required(ErrorMessage = "Refresh token is required")]
        public string Token { get; set; } = string.Empty;
    }
}
