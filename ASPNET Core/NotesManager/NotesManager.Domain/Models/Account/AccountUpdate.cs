using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace NotesManager.Domain.Models.Account
{
    public class AccountUpdate
    {
        [Required(ErrorMessage = "Id is required")]
        [Range(1, int.MaxValue, ErrorMessage = "Id must be greater than 0")]
        public int Id { get; set; }

        [Required(ErrorMessage = "FullName is required")]
        [MaxLength(100, ErrorMessage = "FullName cannot be longer than 100 characters")]
        public string FullName { get; set; } = string.Empty;

        [BindNever]
        [ValidateNever]
        public string Email { get; set; } = string.Empty;

        [BindNever]
        public DateTime JoinedAt { get; set; }

        [BindNever]
        public List<string> Roles { get; set; } = new List<string>();

        [BindNever]
        public bool HasPassword { get; set; }
    }
}
