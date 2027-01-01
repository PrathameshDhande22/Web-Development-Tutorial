using Microsoft.EntityFrameworkCore;
using NotesManager.Data.Configuration;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NotesManager.Data.Models
{
    [EntityTypeConfiguration(typeof(UserSessionConfiguration))]
    public class UserSession
    {
        [Key]
        public Guid Id { get; set; }

        public int UserId { get; set; }

        public string? DeviceName { get; set; }
        public DateTimeOffset ExpiresAt { get; set; }
        public DateTimeOffset? LastUsedAt { get; set; }
        public DateTimeOffset? RevokedAt { get; set; }
        public DateTimeOffset CreatedAt { get; set; }

        [NotMapped]
        public bool IsActive { get => ExpiresAt > DateTimeOffset.UtcNow && !RevokedAt.HasValue; }

        // Navigation Properties
        public ApplicationUser User { get; set; } = null!;
    }
}
