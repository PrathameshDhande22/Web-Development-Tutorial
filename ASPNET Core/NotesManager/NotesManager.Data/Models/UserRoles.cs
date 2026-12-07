using Microsoft.AspNetCore.Identity;

namespace NotesManager.Data.Models
{
    // Inheriting the class for the navigational properties for the tables
    public class UserRoles : IdentityUserRole<int>
    {
        // Navigation Properties
        public ApplicationUser User { get; set; } = null!;
        public ApplicationRole Role { get; set; } = null!;
    }
}
