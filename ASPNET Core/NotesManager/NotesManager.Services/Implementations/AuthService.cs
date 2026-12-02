using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NotesManager.Data.Models;
using NotesManager.Domain.Constants;
using NotesManager.Domain.Models.Auth;
using NotesManager.Services.Interfaces;

namespace NotesManager.Services.Implementations
{
    public sealed class AuthService : IAuthService
    {
        private readonly ILogger<AuthService> logger;
        // Using the instances of the identity inject by the Identity
        private readonly UserManager<ApplicationUser> userManager;
        private readonly SignInManager<ApplicationUser> signInManager;
        private readonly IEmailService emailService;
        private readonly string _AppBaseUrl;

        public AuthService(
            ILogger<AuthService> logger,
            UserManager<ApplicationUser> usermanager,
            SignInManager<ApplicationUser> signInManager,
            IEmailService emailservice,
            IConfiguration configuration
            )
        {
            this.logger = logger;
            this.userManager = usermanager;
            this.signInManager = signInManager;
            this.emailService = emailservice;
            this._AppBaseUrl = configuration.GetValue<string>("App:BaseUrl") ?? string.Empty;
        }

        public async Task<IdentityResult> RegisterAsync(RegisterUser registerUser)
        {
            //TODO: Check the Email if it already exists using the Fluent Validation

            logger.LogInformation("Creating the user with Email={Email}", registerUser.Email);

            // Validation will be done by the controller
            ApplicationUser newUser = new ApplicationUser()
            {
                Email = registerUser.Email,
                FullName = registerUser.FullName,
                EmailConfirmed = false,
                UserName = registerUser.Email
            };

            // Create the user using the UserManager
            IdentityResult result = await userManager.CreateAsync(newUser, registerUser.Password);

            if (!result.Succeeded)
            {
                logger.LogWarning("Create user not succeed for Email={Email} and FullName={FullName}", registerUser.Email, registerUser.FullName);
                return result;
            }

            // User creation is successful then send the email confirmation and add to the user role
            IdentityResult roleResult = await userManager.AddToRoleAsync(newUser, Roles.User);
            if (!roleResult.Succeeded)
            {
                logger.LogWarning("User add to role failed for Email={Email} Errors={Errors}", newUser.Email, roleResult.Errors);
                return roleResult;
            }

            // Email Verification token
            string token = await userManager.GenerateEmailConfirmationTokenAsync(newUser);
            logger.LogInformation("Email Confirmation token generated and ready to sent to Email={Email}", newUser.Email);

            // Send the Email
            string VerificationLink = $"{_AppBaseUrl}/Auth/VerifyAccount?Id={newUser.Id}&Token={token}";

            Dictionary<string, string> emailTemplatePlaceholders = new()
            {
                {"FirstName",newUser.FullName },
                {"Email",newUser.Email },
                {"VerificationLink",VerificationLink },
                {"Expiry",DateTime.UtcNow.ToString("dd/MM/yyyy hh:mm tt") },
                {"AppUrl",_AppBaseUrl },
                {"SupportEmail","support@notesmanager.com" },
                {"CurrentYear",DateTime.UtcNow.Year.ToString() },
                {"LogoUrl",$"{_AppBaseUrl}/images/logo.png" }
            };

            // TODO: Later on Queue these Email Sending in the Background Worker
            await emailService.SendEmailAsync(newUser.Email, "Verify Account", EmailTemplateConstants.VerifyAccountTemplate, emailTemplatePlaceholders);

            return result;
        }
    }
}
