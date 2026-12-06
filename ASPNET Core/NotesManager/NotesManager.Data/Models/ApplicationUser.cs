using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace NotesManager.Data.Models
{
    public class ApplicationUser : IdentityUser<int>
    {
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

        public DateTimeOffset LastLoginAt { get; set; } = DateTimeOffset.UtcNow;
    }
}
