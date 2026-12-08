using System.ComponentModel.DataAnnotations;

namespace NotesManager.Domain.Enums
{
    public enum UserRoles : int
    {
        [Display(Name = "Any role")]
        AnyRole = 1,
        User = 2,
        Admin = 3
    }
}
