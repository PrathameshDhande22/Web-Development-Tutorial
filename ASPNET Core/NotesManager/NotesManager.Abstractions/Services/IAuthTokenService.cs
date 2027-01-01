using NotesManager.Data.Models;
using NotesManager.Domain.Models.Auth;
using NotesManager.Domain.Response;
using System.Security.Claims;

namespace NotesManager.Abstractions.Services
{
    public interface IAuthTokenService
    {
        /// <summary>
        /// Creates the access token and refresh token for the user.
        /// </summary>
        /// <param name="user">User who gets the tokens.</param>
        /// <param name="roles">Roles added to the access token.</param>
        /// <param name="claims">Claims added to the access token.</param>
        /// <param name="session">Existing session to use, or null to create a new one.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The tokens and the hash of the new refresh token.</returns>
        public Task<(UserTokenResponse, string)> IssueToken(ApplicationUser user, IEnumerable<string> roles, IEnumerable<Claim> claims, UserSession? session = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gives new tokens for a valid refresh token and revokes the old one.
        /// The session is revoked if an already used refresh token is sent again.
        /// </summary>
        /// <param name="refreshToken">Current refresh token of the user.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The new tokens, or the reason it failed.</returns>
        public Task<ServiceResult<UserTokenResponse>> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default);

        public Task<ServiceResult<bool>> RevokeUserAsync(string refreshToken, CancellationToken cancellationToken = default);
        public bool IsRevokedAsync(Guid sessionid);
    }
}
