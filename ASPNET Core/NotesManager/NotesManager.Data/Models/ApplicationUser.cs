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

        // Navigational Properties
        public ICollection<Note> Notes { get; set; } = new List<Note>();
        public ICollection<UserRoles> UserRoles { get; set; } = new List<UserRoles>();
        public ICollection<IdentityUserClaim<int>> Claims { get; set; } = new List<IdentityUserClaim<int>>();
        public ICollection<UserRefreshTokens> RefreshTokens { get; set; } = new List<UserRefreshTokens>();
        public ICollection<UserSession> Sessions { get; set; } = new List<UserSession>();
    }
}
