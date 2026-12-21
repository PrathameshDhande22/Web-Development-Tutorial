using Microsoft.EntityFrameworkCore;
using NotesManager.Data.Configuration;
using System.ComponentModel.DataAnnotations;

namespace NotesManager.Data.Models
{
    // Creating the table for storing the hash refresh token
    [EntityTypeConfiguration(typeof(RefreshTokenConfiguration))]
    public class UserRefreshTokens
    {
        [Key]
        public int Id { get; set; }

        public int UserId { get; set; }

        public string Token { get; set; } = string.Empty;

        public DateTimeOffset ExpiresAt { get; set; }

        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

        public DateTimeOffset RevokedAt { get; set; }

        public string? TokenReplacedBy { get; set; }

        // Navigation properties
        public ApplicationUser User { get; set; } = null!;

    }
}
