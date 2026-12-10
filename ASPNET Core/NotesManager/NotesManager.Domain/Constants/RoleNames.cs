namespace NotesManager.Domain.Constants
{
    public class RoleNames
    {
        /// <summary>Administrator role.</summary>
        public const string Admin = "Admin";

        /// <summary>Normal user role. Every new account gets it.</summary>
        public const string User = "User";

        /// <summary>Allows either the Admin or the User role.</summary>
        public const string AdminUser = "Admin,User";
    }
}
