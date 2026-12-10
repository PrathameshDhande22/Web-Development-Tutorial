using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using NotesManager.Data.Models;
using NotesManager.Domain.Constants;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;

namespace NotesManager.Services.Common
{
    // Using the Custom Claims Principal
    public class NotesManagerClaimsPrincipal : UserClaimsPrincipalFactory<ApplicationUser, ApplicationRole>
    {
        public NotesManagerClaimsPrincipal(
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager,
            IOptions<IdentityOptions> identityOptions
        ) : base(userManager, roleManager, identityOptions)
        {

        }

        // Overriding the method for generating the custom claims
        protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
        {
            ClaimsIdentity identity = await base.GenerateClaimsAsync(user);

            // Create the new claim
            Claim claim = new Claim(ClaimNameTypes.FullName, user.FullName);

            // Add the our new custom claim
            identity.AddClaim(claim);
            return identity;
        }
    }
}
