using Microsoft.AspNetCore.Mvc;
using NotesManager.Domain.Enums;

namespace NotesManager.Domain.Models.Admin
{
    public class UserSearchQuery
    {
        public UserRoles Roles { get; set; } = UserRoles.AnyRole; // Default when no role is sent

        [FromQuery(Name = "q")]
        public string Query { get; set; } = string.Empty;
        public int Page { get; set; } = 1;
    }
}
