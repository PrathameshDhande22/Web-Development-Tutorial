using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NotesManager.Data.Models;
using NotesManager.Domain.Constants;

namespace NotesManager.Data
{
    /// <summary>
    /// Seeds the required data which is required when created or setupping the database for the first time using the EF tools. 
    /// </summary>
    public static class DbInitalizer
    {
        // Static class method for seeding the data using the UseSeeding method of Ef core
        public static void Initialize(DbContext context, bool perform)
        {
            // Typecast the context to the original context
            NoteDbContext noteDbContext = (NoteDbContext)context;

            // Seeding the category
            if (!noteDbContext.Category.Any())
            {
                List<Category> categories = new List<Category>(){
                    new() { Name = "Home", Color = "gray" },
                    new() { Name = "Ideas", Color = "amber" },
                    new() { Name = "Money", Color = "orange" },
                    new() { Name = "Personal", Color = "green" },
                    new() { Name = "Travel", Color = "blue" },
                    new() { Name = "Work", Color = "pink" }
                };

                noteDbContext.AddRange(categories);
            }

            // Seeding the Roles for identity Framework
            if (!noteDbContext.Roles.Any())
            {
                List<ApplicationRole> roles = [
                    new (){
                        Name=RoleNames.Admin,
                        NormalizedName=RoleNames.Admin.ToUpper()
                    },
                    new (){
                        Name=RoleNames.User,
                        NormalizedName=RoleNames.User.ToUpper()
                    }
                    ];

                noteDbContext.Roles.AddRange(roles);
            }

            // Saving to the database
            noteDbContext.SaveChanges();
        }

        /// <summary>
        /// Seeds the default admin account (admin@notesmanager.com) if it does not exist.
        /// </summary>
        /// <param name="builder">Application builder.</param>
        public static async Task SeedIdentity(this IApplicationBuilder builder)
        {
            await using var scope = builder.ApplicationServices.CreateAsyncScope();

            // Create our own scope for these to get the scope services
            UserManager<ApplicationUser> usermanager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            ILoggerFactory loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();
            ILogger logger = loggerFactory.CreateLogger("DbInitializer");

            logger.LogInformation("Seeding the Admin user identity");

            // Create the Admin User
            ApplicationUser adminUser = new()
            {
                Email = "admin@notesmanager.com",
                CreatedAt = DateTimeOffset.UtcNow,
                FullName = "Notes Manager Admin",
                UserName = "admin@notesmanager.com",
                EmailConfirmed = true
            };

            var user = await usermanager.FindByEmailAsync(adminUser.Email);
            if (user == null)
            {
                logger.LogInformation("Admin not found inserting the admin");

                // Create the admin
                IdentityResult result = await usermanager.CreateAsync(adminUser, "Admin1234@");
                if (!result.Succeeded)
                {
                    logger.LogError("Failed to Add the Admin");
                }

                // Assign the role to the admin
                IdentityResult roleResult = await usermanager.AddToRoleAsync(adminUser, "Admin");
                if (!roleResult.Succeeded)
                {
                    logger.LogError("Failed to assign the role as Admin to the admin@notesmanager.com");
                }

                logger.LogInformation("Admin inserted");
            }
            else
            {
                logger.LogInformation("Admin user found skipping the insertion part");
            }
            logger.LogInformation("Admin Seeding Identity completed");
        }
    }
}
