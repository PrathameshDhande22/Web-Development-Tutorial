using System.ComponentModel.DataAnnotations;

namespace NotesManager.Domain.Models.Auth
{
    public class ResendVerificationRequest
    {
        [EmailAddress(ErrorMessage = "Enter the valid email address")]
        [Required(ErrorMessage = "Email is required")]
        public string Email { get; set; } = string.Empty;
    }
}
