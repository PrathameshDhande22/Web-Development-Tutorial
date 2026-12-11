using System.ComponentModel.DataAnnotations;

namespace NotesManager.Domain.Models.Admin
{
    public class UserClaimAssign
    {
        [Required(ErrorMessage = "UserId is required")]
        public int Id { get; set; }

        [Required(ErrorMessage = "Claim type to be assigned to User")]
        public string ClaimType { get; set; } = string.Empty;

        [Required(ErrorMessage = "Claim Value to be assigned to User")]
        public string ClaimValue { get; set; } = string.Empty;
    }
}
