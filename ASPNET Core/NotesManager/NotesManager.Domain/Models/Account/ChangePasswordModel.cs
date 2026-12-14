using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace NotesManager.Domain.Models.Account
{
    public class ChangePasswordModel
    {
        [Required(ErrorMessage = "Current password is required")]
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "New password is required.")]
        [DataType(DataType.Password)]
        [Length(8, 40, ErrorMessage = "Password must be between 8 to 40 characters.")]
        [RegularExpression(@"^(?=.*[A-Z])(?=.*[a-z])(?=.*[0-9])(?=.*[^A-Za-z0-9]).+$",
            ErrorMessage = "Password must contain an uppercase letter, a lowercase letter, a number and a symbol.")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirm password is required")]
        [DataType(DataType.Password)]
        [Compare(nameof(NewPassword), ErrorMessage = "Confirm password must be same as password.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [BindNever]
        [ValidateNever] // Avoiding for getting the validating these field
        public bool HasPassword { get; set; }
    }
}
