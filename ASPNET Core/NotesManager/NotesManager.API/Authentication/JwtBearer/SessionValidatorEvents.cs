using Microsoft.AspNetCore.Authentication.JwtBearer;
using NotesManager.Abstractions.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace NotesManager.API.Authentication.JwtBearer
{
    public sealed class SessionValidatorEvents : JwtBearerEvents
    {
        // Injecting the services in the events we created
        private readonly ILogger<SessionValidatorEvents> _logger;
        private readonly IAuthTokenService authTokenService;

        public SessionValidatorEvents(ILogger<SessionValidatorEvents> logger, IAuthTokenService authTokenService)
        {
            _logger = logger;
            this.authTokenService = authTokenService;
        }

        // Overriding the token validated method for validating the session is expired or not
        public override async Task TokenValidated(TokenValidatedContext context)
        {
            _logger.LogDebug("Checking the token validation extracting the session id from the Principals");

            // Get the sid from the claims
            string? sid = context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sid);
            if (string.IsNullOrWhiteSpace(sid))
            {
                _logger.LogDebug("Session id not found for the authenticated request");
                context.Fail("Session id not found");
                return;
            }

            // Parse the sessionid to the guid
            if(!Guid.TryParse(sid,out Guid sessionId))
            {
                _logger.LogWarning("Got the invalid Sessionid from the Principals, Sessionid={id}", sid);
                context.Fail("Invalid Session");
                return;
            }

            _logger.LogDebug("Got the valid SessionId and parsed to Guid Sessionid={id}",sessionId);

            // Call the token service for checking the session id
            bool active = authTokenService.IsRevokedAsync(sessionId);
            if (active)
            {
                _logger.LogDebug("The session id is already revoked but still the api hit the endpoint for sessionid={Id}", sessionId);
                context.Fail("Session has been revoked");
            }
        }
    }
}
