using NotesManager.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace NotesManager.Domain.Models.Admin
{
    public class AssignRole
    {
        [Range(1, int.MaxValue, ErrorMessage = "User is required")]
        public int UserId { get; set; }

        [Required(ErrorMessage = "Role is required")]
        public Roles Role { get; set; }

        [Required(ErrorMessage = "Role enabling is required")]
        public bool ToEnable { get; set; }
    }
}
