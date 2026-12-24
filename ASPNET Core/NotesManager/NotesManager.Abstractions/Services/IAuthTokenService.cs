using NotesManager.Data.Models;
using System.Security.Claims;

namespace NotesManager.Abstractions.Services
{
    public interface IAuthTokenService
    {
        public string CreateToken(ApplicationUser user, IEnumerable<string> roles, IEnumerable<Claim> claims);

        public Task<string> GenerateRefreshToken(string Email, int UserId, CancellationToken cancellationToken = default);
    }
}
