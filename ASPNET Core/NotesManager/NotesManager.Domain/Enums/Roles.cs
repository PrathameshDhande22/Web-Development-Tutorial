using System.ComponentModel.DataAnnotations;

namespace NotesManager.Domain.Enums
{
    public enum Roles : int
    {
        /// <summary>No role filter. Used only for searching, cannot be assigned.</summary>
        [Display(Name = "Any role")]
        AnyRole = 1,
        /// <summary>Normal user.</summary>
        User = 2,
        /// <summary>Administrator with access to the admin area.</summary>
        Admin = 3
    }
}
