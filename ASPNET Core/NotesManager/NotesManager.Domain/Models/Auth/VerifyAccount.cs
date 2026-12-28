using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace NotesManager.Domain.Models.Auth
{
    public sealed class VerifyAccount
    {
        [Required(ErrorMessage = "User id is required to verify the account")]
        public int Id { get; set; }

        [Required(ErrorMessage = "Token is required to verify the account")]
        public string Token { get; set; } = string.Empty;

        [BindNever]
        [JsonIgnore] // Ignoring these field from rendering in the api docs
        public bool IsVerified { get; set; }

        [BindNever]
        [JsonIgnore]
        public string Message { get; set; } = string.Empty;
    }
}
