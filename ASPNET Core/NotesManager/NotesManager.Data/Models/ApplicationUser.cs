using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NotesManager.Data.Configuration;
using System.ComponentModel.DataAnnotations;

namespace NotesManager.Data.Models
{
    // Inheriting the Class to extend and customize the Identity user properties
    [EntityTypeConfiguration(typeof(ApplicationUserConfiguration))] // Apply the configuration for avoiding some columns to be created
    public class ApplicationUser : IdentityUser<int>
    {
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

        public DateTimeOffset LastLoginAt { get; set; } = DateTimeOffset.UtcNow;
    }
}
