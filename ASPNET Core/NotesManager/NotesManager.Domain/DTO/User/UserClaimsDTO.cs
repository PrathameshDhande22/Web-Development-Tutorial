using System.Security.Claims;

namespace NotesManager.Domain.DTO.User
{
    public class UserClaimsDTO : UserDTO
    {
        public List<Claim> Claims { get; set; } = new List<Claim>();
    }
}
