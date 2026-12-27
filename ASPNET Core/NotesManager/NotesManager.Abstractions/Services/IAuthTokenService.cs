using NotesManager.Data.Models;
using NotesManager.Domain.Models.Auth;
using System.Security.Claims;

namespace NotesManager.Abstractions.Services
{
    public interface IAuthTokenService
    {
        public Task<UserTokenResponse> IssueToken(ApplicationUser user, IEnumerable<string> roles, IEnumerable<Claim> claims, CancellationToken cancellationToken = default);
    }
}
