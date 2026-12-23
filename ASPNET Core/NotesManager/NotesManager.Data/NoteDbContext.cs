using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NotesManager.Data.Configuration;
using NotesManager.Data.Models;

namespace NotesManager.Data
{
    // Inheriting the DbContext class with Identity DbContext
    public class NoteDbContext : IdentityDbContext<
        ApplicationUser,
        ApplicationRole,
        int,
        IdentityUserClaim<int>,
        UserRoles,
        IdentityUserLogin<int>,
        IdentityRoleClaim<int>,
        IdentityUserToken<int>>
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
        public DbSet<UserRefreshTokens> RefreshTokens { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.ApplyConfiguration(new ApplicationUserConfiguration());
            builder.ApplyConfiguration(new ApplicationRoleConfiguration());
            builder.ApplyConfiguration(new UserRolesConfiguration());
            builder.Entity<IdentityUserClaim<int>>().ToTable("UserClaims");
            builder.Entity<IdentityUserLogin<int>>().ToTable("UserLogins");
            builder.Entity<IdentityUserToken<int>>().ToTable("UserTokens");
            builder.Entity<IdentityRoleClaim<int>>().ToTable("RoleClaims");
        }
    }
}
