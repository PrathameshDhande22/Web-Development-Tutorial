using System.ComponentModel.DataAnnotations;

namespace NotesManager.Domain.Models.Auth
{
    public class UserResetPassword
    {
        [Required(ErrorMessage = "Token is required for validating the password")]
        public string Token { get; set; } = string.Empty;

        [Required(ErrorMessage = "User id is required for resetting the password")]
        [Range(1, int.MaxValue, ErrorMessage = "UserId must be greater than zero")]
        public int UserId { get; set; }
    }
}
