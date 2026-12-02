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
            // Firstly check if the user with that email already exists or not
            ApplicationUser? user = await userManager.FindByEmailAsync(registerUser.Email);

            if (user != null)
            {
                logger.LogInformation("User with these Email={Email} and Id={Id} already exists", user.Email, user.Id);
                return IdentityResult.Failed([new IdentityError() {
                    Code="Email",
                    Description="An account with these email already exists"
                }]);
            }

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
            logger.LogInformation("Email Confirmation token generated and ready to sent to Email={Email}", newUser?.Email);

            // Send the Email
            string VerificationLink = $"{_AppBaseUrl}/VerifyAccount?Id={newUser?.Id}&Token={token}";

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
            await emailService.SendEmailAsync(newUser?.Email!, "Verify Account", EmailTemplateConstants.VerifyAccountTemplate, emailTemplatePlaceholders);

            return result;
        }

        public async Task<ServiceResult<bool>?> ConfirmAccountAsync(int UserId, string Token)
        {
            ApplicationUser? user = await userManager.FindByIdAsync(UserId.ToString());
            if (user == null)
            {
                logger.LogWarning("User with Id={UserId} not found but provided the Verification Token as {Token}", UserId, Token);

                return null;
            }

            if (user.EmailConfirmed)
            {
                logger.LogInformation("Tried verifying the account which was already verified for UserId={userId} Email={Email}", UserId, user.Email);
                return ServiceResult<bool>.Fail("Account is already verified");
            }

            // Confirm the password using the usermanager only
            IdentityResult confirmationResult = await userManager.ConfirmEmailAsync(user, Token);
            if (!confirmationResult.Succeeded)
            {
                logger.LogWarning("Email Confirmation Failed");
                return ServiceResult<bool>.Fail("Email confirmation Failed");
            }

            return ServiceResult<bool>.Ok(true, "Email verified successfully");
        }
    }
}
