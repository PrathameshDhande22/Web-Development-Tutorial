using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;

namespace NotesManager.Domain.Models.Auth
{
    public sealed class VerifyAccount
    {
        [Required(ErrorMessage = "User id is required to verify the account")]
        public int Id { get; set; }

        [Required(ErrorMessage = "Token is required to verify the account")]
        public string Token { get; set; } = string.Empty;

        [BindNever]
        public bool IsVerified { get; set; }

        [BindNever]
        public string Message { get; set; } = string.Empty;
    }
}
