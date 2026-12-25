using Microsoft.EntityFrameworkCore;
using NotesManager.Data.Configuration;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NotesManager.Data.Models
{
    // Creating the table for storing the hash refresh token
    [EntityTypeConfiguration(typeof(RefreshTokenConfiguration))]
    public class UserRefreshTokens
    {
        [Key]
        public int Id { get; set; }

        public string Token { get; set; } = string.Empty;

        public Guid SessionId { get; set; }

        public DateTimeOffset ExpiresAt { get; set; }

        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

        public DateTimeOffset? RevokedAt { get; set; }

        public string? TokenReplacedBy { get; set; }

        [NotMapped] // Specifying these property from being excluded from the db migrations
        public bool IsActive { get => RevokedAt is null && ExpiresAt > DateTimeOffset.UtcNow; }

        // Navigation properties
        public UserSession Session { get; set; } = null!;
    }
}
