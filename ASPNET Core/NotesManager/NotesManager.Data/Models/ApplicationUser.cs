using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace NotesManager.Data.Models
{
    // Inheriting the Class to extend and customize the Identity user properties
    // NOTE: Configuration is applied in NoteDbContext.OnModelCreating (after base.OnModelCreating),
    // because [EntityTypeConfiguration] runs before Identity's defaults and gets overwritten by them.
    public class ApplicationUser : IdentityUser<int>
    {
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

        public DateTimeOffset LastLoginAt { get; set; } = DateTimeOffset.UtcNow;
    }
}
