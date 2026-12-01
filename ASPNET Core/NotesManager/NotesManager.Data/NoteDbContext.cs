using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NotesManager.Data.Models;

namespace NotesManager.Data
{
    // Inheriting the DbContext class with Identity DbContext
    public class NoteDbContext : IdentityDbContext<ApplicationUser, IdentityRole<int>, int>
    {
        // These constructor is required when creating the db context
        public NoteDbContext(DbContextOptions<NoteDbContext> options) : base(options)
        {

        }

        // Adding the entity for in the dbcontext
        public DbSet<Note> Notes { get; set; }
        public DbSet<Category> Category { get; set; }
        public DbSet<NoteHistory> NoteHistory { get; set; }
        public DbSet<NoteAttachments> NoteAttachments { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Specifying the Table name explicitly to avoid generating the default Names
            builder.Entity<IdentityRole<int>>().ToTable("Roles");
            builder.Entity<IdentityUserRole<int>>().ToTable("UserRoles");
        }
    }
}
