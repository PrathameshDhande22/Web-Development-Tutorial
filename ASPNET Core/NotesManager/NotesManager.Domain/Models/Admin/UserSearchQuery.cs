using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using NotesManager.Domain.Constants;
using RoleEnum = NotesManager.Domain.Enums.Roles;

namespace NotesManager.Domain.Models.Admin
{
    public class UserSearchQuery
    {
        public RoleEnum Roles { get; set; } = RoleEnum.AnyRole; // Default when no role is sent

        [FromQuery(Name = "q")]
        public string Query { get; set; } = string.Empty;
        public int Page { get; set; } = 1;

        [BindNever]
        public int PageSize { get; set; } = UserConstants.PageSize;
    }
}
