using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using NotesManager.Data.Models;
using NotesManager.Services.Interfaces;

namespace NotesManager.Services.Implementations
{
    public sealed class AuthService : IAuthService
    {
        private readonly ILogger<AuthService> logger;
        // Using the instances of the identity inject by the Identity
        private readonly UserManager<ApplicationUser> userManager;
        private readonly SignInManager<ApplicationUser> signInManager;
        private readonly RoleManager<IdentityRole<int>> roleManager;
        private readonly IEmailService emailService;

        public AuthService(
            ILogger<AuthService> logger,
            UserManager<ApplicationUser> usermanager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole<int>> roleManager,
            IEmailService emailservice
            )
        {
            this.logger = logger;
            this.userManager = usermanager;
            this.signInManager = signInManager;
            this.roleManager = roleManager;
            this.emailService = emailservice;
        }
    }
}
