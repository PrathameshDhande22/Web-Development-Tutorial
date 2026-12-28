using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NotesManager.Abstractions.Services;
using NotesManager.Data.Models;
using NotesManager.Domain.Constants;
using NotesManager.Domain.Models.Account;
using NotesManager.Domain.Models.Auth;
using NotesManager.Domain.Response;
using System.Security.Claims;
using System.Threading.Tasks;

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
        private readonly IAuthTokenService authTokenService;

        public AuthService(
            ILogger<AuthService> logger,
            UserManager<ApplicationUser> usermanager,
            SignInManager<ApplicationUser> signInManager,
            IEmailService emailservice,
            IConfiguration configuration,
            IAuthTokenService authTokenService
            )
        {
            this.logger = logger;
            this.userManager = usermanager;
            this.signInManager = signInManager;
            this.emailService = emailservice;
            this._AppBaseUrl = configuration.GetValue<string>("App:BaseUrl") ?? string.Empty;
            this.authTokenService = authTokenService;
        }

        /// <inheritdoc/>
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
            IdentityResult roleResult = await userManager.AddToRoleAsync(newUser, RoleNames.User);
            if (!roleResult.Succeeded)
            {
                logger.LogWarning("User add to role failed for Email={Email} Errors={Errors}", newUser.Email, roleResult.Errors);
                return roleResult;
            }

            // Assign the claim to the user role
            Claim createNoteClaim = new Claim(ClaimNameTypes.Permission, ClaimValues.CreateNote);
            Claim exportNoteClaim = new Claim(ClaimNameTypes.Permission, ClaimValues.ExportNotes);
            IdentityResult claimAddResult = await userManager.AddClaimsAsync(newUser, [createNoteClaim, exportNoteClaim]);
            if (!claimAddResult.Succeeded)
            {
                logger.LogInformation("Failed to add the CreateNote claim to the User={UserId} Errors={Errors}", newUser.Id, claimAddResult.Errors);
                return claimAddResult;
            }

            await SendEmailVerificationAsync(newUser);
            return result;
        }

        public async Task<ServiceResult<bool>> ResendEmailVerificationAsync(string email, CancellationToken cancellationToken = default)
        {
            logger.LogDebug("Resending the email verification for {email}", email);
            ApplicationUser? user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                logger.LogWarning("user not found with Email={Email}", email);
                return ServiceResult<bool>.Error("User with these email does not exists");
            }

            await SendEmailVerificationAsync(user);
            logger.LogDebug("Sent the email verification email to {Email}", email);
            return ServiceResult<bool>.Ok(true, "Email verification sent");
        }

        /// <inheritdoc/>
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
                logger.LogWarning("Email Confirmation Failed for UserId={UserId} Errors={Errors}", UserId, string.Join(", ", confirmationResult.Errors.Select(e => e.Code + ":" + e.Description)));
                return ServiceResult<bool>.Fail("Email confirmation Failed");
            }

            // Send the welcome email
            await SendWelcomeEmailAsync(user);

            return ServiceResult<bool>.Ok(true, "Email verified successfully");
        }

        /// <inheritdoc/>
        public async Task<SignInResult> LoginUserAsync(LoginUser user)
        {
            logger.LogInformation("User is trying to logging to the system with Email={Email}", user.Email);

            ApplicationUser? applicationUser = await userManager.FindByEmailAsync(user.Email);
            if (applicationUser == null)
            {
                logger.LogInformation("Email={Email} doesn't exist, register first", user.Email);

                return SignInResult.Failed;
            }

            SignInResult signinResult = await signInManager.PasswordSignInAsync(applicationUser, user.Password, true, lockoutOnFailure: true);

            if (signinResult.Succeeded)
            {
                logger.LogInformation("Password check was successful for the User={UserId} for Email={Email}", applicationUser.Id, applicationUser.Email);

                applicationUser.LastLoginAt = DateTimeOffset.UtcNow;
                await userManager.UpdateAsync(applicationUser);
                return SignInResult.Success;
            }

            if (signinResult.IsNotAllowed)
            {
                if (!await userManager.CheckPasswordAsync(applicationUser, user.Password))
                {
                    // Count the wrong password, so this path is covered by the lockout as well
                    await userManager.AccessFailedAsync(applicationUser);
                    logger.LogInformation("Incorrect Password entered for unverified userId={userid}", applicationUser.Id);
                    return SignInResult.Failed;
                }

                // Send the email verification
                await SendEmailVerificationAsync(applicationUser);

                logger.LogInformation("Email is not confirmed for the user={UserId}", applicationUser.Id);
                return SignInResult.NotAllowed;
            }

            if (signinResult.IsLockedOut)
            {
                logger.LogWarning("User={UserId} is locked out after too many failed logins", applicationUser.Id);
                return SignInResult.LockedOut;
            }

            logger.LogInformation("Incorrect Password entered for userId={userid} when trying to login with Email={Email}", applicationUser.Id, applicationUser.Email);

            return SignInResult.Failed;
        }


        public UserTokenResponse RefreshAccessTokenAsync(string refreshToken,CancellationToken cancellationToken = default)
        {
            logger.LogDebug("Refreshing the Access and Rotating the Refresh token for token={token}", refreshToken);

            
        }

        public async Task<ServiceResult<UserTokenResponse>?> LoginUserAsync(string email, string password, CancellationToken cancellationToken = default)
        {
            logger.LogDebug("User is trying to logging to the system with Email={Email}", email);

            ApplicationUser? applicationUser = await userManager.FindByEmailAsync(email);
            if (applicationUser == null)
            {
                logger.LogWarning("Email={Email} doesn't exist, register first", email);

                return ServiceResult<UserTokenResponse>.Fail("Incorrect email or password");
            }

            logger.LogDebug("Now checking if the password is correct or not for {Email}", applicationUser.Email);

            // Check the entered password
            SignInResult passwordCheckResult = await signInManager.CheckPasswordSignInAsync(applicationUser, password, true);

            if (passwordCheckResult.Succeeded)
            {
                logger.LogInformation("Password check was successful for the User={UserId} for Email={Email}", applicationUser.Id, applicationUser.Email);

                applicationUser.LastLoginAt = DateTimeOffset.UtcNow;
                await userManager.UpdateAsync(applicationUser);

                // Get the Roles and Claims of the user
                IList<string> userRoles = await userManager.GetRolesAsync(applicationUser);

                IList<Claim> userClaims = await userManager.GetClaimsAsync(applicationUser);

                // Generate the refresh token and access token
                UserTokenResponse tokenResponse = await authTokenService.IssueToken(applicationUser, userRoles, userClaims, cancellationToken);
                logger.LogDebug("Generated the refresh token and Access token for {Email} hence can be login now", applicationUser.Email);

                return ServiceResult<UserTokenResponse>.Ok(tokenResponse, "User loggedIn successfully");
            }

            if (passwordCheckResult.IsNotAllowed)
            {
                if (!await userManager.CheckPasswordAsync(applicationUser, password))
                {
                    // Count the wrong password, so this path is covered by the lockout as well
                    await userManager.AccessFailedAsync(applicationUser);
                    logger.LogInformation("Incorrect Password entered for unverified userId={userid}", applicationUser.Id);
                    return ServiceResult<UserTokenResponse>.Fail("Incorrect password entered");
                }

                // Send the email verification
                await SendEmailVerificationAsync(applicationUser);

                logger.LogInformation("Email is not confirmed for the user={UserId}", applicationUser.Id);
                return null;
            }

            if (passwordCheckResult.IsLockedOut)
            {
                logger.LogWarning("User={UserId} is locked out after too many failed logins", applicationUser.Id);
                return ServiceResult<UserTokenResponse>.Fail("User is locked out");
            }

            logger.LogInformation("Incorrect Password entered for userId={userid} when trying to login with Email={Email}", applicationUser.Id, applicationUser.Email);

            return ServiceResult<UserTokenResponse>.Fail("Incorrect password or email");
        }

        #region Email 
        /// <inheritdoc/>
        private async Task SendEmailVerificationAsync(ApplicationUser user)
        {
            // Email Verification token
            string token = await userManager.GenerateEmailConfirmationTokenAsync(user);
            logger.LogInformation("Email Confirmation token generated and ready to sent to Email={Email}", user.Email);

            // Send the Email
            string VerificationLink = $"{_AppBaseUrl}/VerifyAccount?Id={user.Id}&Token={Uri.EscapeDataString(token)}";

            Dictionary<string, string> emailTemplatePlaceholders = new()
            {
                {"FirstName",user.FullName },
                {"Email",user.Email! },
                {"VerificationLink",VerificationLink },
                {"Expiry",DateTime.UtcNow.ToString("dd/MM/yyyy hh:mm tt") },
                {"AppUrl",_AppBaseUrl },
                {"SupportEmail","support@notesmanager.com" },
                {"CurrentYear",DateTime.UtcNow.Year.ToString() },
                {"LogoUrl",$"{_AppBaseUrl}/images/logo.png" }
            };

            await emailService.QueueEmailAsync(user.Email!, "Verify Account", EmailTemplateConstants.VerifyAccountTemplate, emailTemplatePlaceholders);
        }

        private Task SendWelcomeEmailAsync(ApplicationUser user)
        {
            Dictionary<string, string> emailPlaceholders = new()
            {
                {"FirstName",user.FullName },
                {"Email",user.Email??string.Empty },
                {"DashboardUrl",string.Concat(_AppBaseUrl,"/Dashboard") },
                {"AppUrl",_AppBaseUrl },
                {"SupportEmail","support@notesmanager.com" },
                {"CurrentYear",DateTime.UtcNow.Year.ToString() },
                {"LogoUrl",$"{_AppBaseUrl}/images/logo.png" }
            };

            return emailService.QueueEmailAsync(user.Email!, "Welcome to Notes Manager", EmailTemplateConstants.WelcomeEmailTemplate, emailPlaceholders);
        }

        private Task SendPasswordResetEmailAsync(ApplicationUser user, string token)
        {
            Dictionary<string, string> emailPlaceholders = new()
            {
                {"FirstName",user.FullName },
                {"Email",user.Email??string.Empty },
                {"ResetLink",string.Concat(_AppBaseUrl,$"/ResetPassword?token={Uri.EscapeDataString(token)}&UserId={user.Id}") },
                {"Expiry",DateTimeOffset.UtcNow.ToString("dd/MM/yyyy HH:mm:ss tt") },
                {"AppUrl",_AppBaseUrl },
                {"SupportEmail","support@notesmanager.com" },
                {"CurrentYear",DateTime.UtcNow.Year.ToString() },
                {"LogoUrl",$"{_AppBaseUrl}/images/logo.png" }
            };
            return emailService.QueueEmailAsync(user.Email!, "Reset Password", EmailTemplateConstants.ResetPasswordTemplate, emailPlaceholders);
        }
        #endregion

        /// <inheritdoc/>
        public async Task SignOutAsync()
        {
            await signInManager.SignOutAsync();
        }

        /// <inheritdoc/>
        public async Task ForceSignOutAsync(int userid)
        {
            ApplicationUser? user = await userManager.FindByIdAsync(userid.ToString());
            if (user == null)
            {
                logger.LogInformation("User not found with Id={Id} when trying to force sign out", userid);
                return;
            }
            // Update the SecurityStamp to invalidate all existing sessions
            await userManager.UpdateSecurityStampAsync(user);
            logger.LogInformation("Security stamp updated for UserId={UserId}, all existing sessions are invalidated", userid);
        }

        /// <inheritdoc/>
        public async Task<bool> IsEmailAvailable(string Email)
        {
            ApplicationUser? user = await userManager.FindByEmailAsync(Email);
            return user == null;
        }

        /// <inheritdoc/>
        public async Task<IdentityResult?> ChangePasswordAsync(int userid, ChangePasswordModel changePassword)
        {
            logger.LogInformation("User with Id={UserId} is trying to change the password", userid);

            // Check the New Password and Confirm Password are same or not
            if (changePassword.NewPassword != changePassword.ConfirmPassword)
            {
                logger.LogInformation("New password and confirm password do not match for UserId={UserId}", userid);
                return IdentityResult.Failed(new IdentityError()
                {
                    Code = "ConfirmPassword",
                    Description = "New password and confirm password do not match"
                });
            }

            // Current Password and New Password should not be same
            if (changePassword.CurrentPassword == changePassword.NewPassword)
            {
                logger.LogInformation("Current password and new password are same for UserId={UserId}", userid);
                return IdentityResult.Failed(new IdentityError()
                {
                    Code = "NewPassword",
                    Description = "Current password and new password should not be same"
                });
            }

            ApplicationUser? user = await userManager.FindByIdAsync(userid.ToString());
            if (user == null)
            {
                logger.LogInformation("User not found with Id={Id} when trying to change the password", userid);
                return null;
            }

            bool hasPassword = await userManager.HasPasswordAsync(user);

            return !hasPassword ? await userManager.AddPasswordAsync(user, changePassword.NewPassword) : await userManager.ChangePasswordAsync(user, changePassword.CurrentPassword, changePassword.NewPassword);
        }

        /// <inheritdoc/>
        public async Task<ServiceResult<bool>> ResetPasswordAsync(string email)
        {
            logger.LogInformation("Resetting the Password for the User={email}", email);
            ApplicationUser? user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                logger.LogInformation("User ={email} not found", email);
                return ServiceResult<bool>.Fail("User with these email not exists");
            }

            logger.LogInformation("Generating the password reset tokens for the User with Id={id} and Email={Email}", user.Id, user.Email);
            // Generate the password reset token
            string token = await userManager.GeneratePasswordResetTokenAsync(user);

            if (string.IsNullOrWhiteSpace(token))
            {
                logger.LogWarning("Token not generated for the UserId={Id}", user.Id);
                return ServiceResult<bool>.Fail("Failed to generate the Password reset token try after sometime");
            }

            // Send the Email
            logger.LogInformation("Sending the email for reset Password to UserId={UserId} and Email={Email}", user.Id, user.Email!);
            await SendPasswordResetEmailAsync(user, token);
            return ServiceResult<bool>.Ok(true, "Reset Password email sent");
        }

        /// <inheritdoc/>
        public async Task<bool> UserHasPasswordAsync(int userId)
        {
            ApplicationUser? user = await userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                logger.LogWarning("User not found with Id={Id}", userId);
                return false;
            }
            return await userManager.HasPasswordAsync(user);
        }

        /// <inheritdoc/>
        public async Task<ServiceResult<bool>> VerifyResetPasswordTokenAsync(int userId, string token)
        {
            logger.LogInformation("Verifying the Reset Password token for UserId={Userid}", userId);
            ApplicationUser? user = await userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                logger.LogInformation("While verifying the reset password for UserId={UserId} does not exists", userId);
                return ServiceResult<bool>.Fail("User not found");
            }

            // Verify the provided token
            bool isValid = await userManager.VerifyUserTokenAsync(user, userManager.Options.Tokens.PasswordResetTokenProvider, "ResetPassword", token);

            logger.LogInformation("Verified the Token for resetting the password for UserId={Userid}", user.Id);

            return isValid ? ServiceResult<bool>.Ok(true, "Reset Password Verified") : ServiceResult<bool>.Fail("Invalid Token");
        }

        /// <inheritdoc/>
        public async Task<ServiceResult<bool>> ResetPasswordAsync(ResetPasswordViewModel resetPassword)
        {
            // Checking the Password
            if (!resetPassword.Password.Equals(resetPassword.ConfirmPassword))
            {
                logger.LogInformation("Password and ConfirmPassword Mismatch for the UserId={UserId}", resetPassword.UserId);
                return ServiceResult<bool>.Fail("Password and Confirm Password must be same");
            }

            logger.LogInformation("Verifying the Reset Password token for UserId={Userid}", resetPassword.UserId);
            ApplicationUser? user = await userManager.FindByIdAsync(resetPassword.UserId.ToString());
            if (user == null)
            {
                logger.LogInformation("While verifying the reset password for UserId={UserId} does not exists", resetPassword.UserId);
                return ServiceResult<bool>.Fail("User not found");
            }

            // Reset the Password 
            logger.LogInformation("Resetting the userId={UserId},email={Email}", user.Id, user.Email);

            IdentityResult result = await userManager.ResetPasswordAsync(user, resetPassword.Token, resetPassword.Password);

            if (result.Succeeded)
            {
                // Logout from all the sessions
                await userManager.UpdateSecurityStampAsync(user);

                logger.LogInformation("Successfully resetted the password For UserId={Userid}", user.Id);
                return ServiceResult<bool>.Ok(true, "Password resetted successfully");
            }
            logger.LogInformation("Failed to reset the password for the UserId={Userid}", user.Id);

            return ServiceResult<bool>.Fail(result.Errors.FirstOrDefault()?.Description ?? "Failed to reset the password");
        }

        #region External Providers
        /// <inheritdoc/>
        public AuthenticationProperties ConfigureExternalLogin(string Provider, string ReturnUrl)
        {
            return signInManager.ConfigureExternalAuthenticationProperties(Provider, ReturnUrl);
        }

        private async Task<(IdentityResult, ApplicationUser?)> CreateExternalUserAsync(ExternalLoginInfo externalLoginInfo)
        {
            // Extract the email
            logger.LogInformation("Creating the external user");
            string? email = externalLoginInfo.Principal.FindFirstValue(ClaimTypes.Email);
            if (string.IsNullOrWhiteSpace(email))
            {
                logger.LogInformation("Email not found when creating the external login user");
                return (IdentityResult.Failed(new IdentityError()
                {
                    Description = "Email not recieved from external provider"
                }), null);
            }

            // Check if the user exists if found then link
            ApplicationUser? user = await userManager.FindByEmailAsync(email);
            if (user != null)
            {
                logger.LogInformation("User with these Email={Email} is already present logging the user", user.Email);

                IdentityResult loginresult = await userManager.AddLoginAsync(user, externalLoginInfo);

                if (loginresult.Succeeded)
                {
                    user.LastLoginAt = DateTime.UtcNow;
                    await userManager.UpdateAsync(user);
                }

                // Signin the existing user
                await signInManager.SignInAsync(user, true);

                logger.LogInformation("Email={Email} sign in the user", user.Email);

                return (loginresult, user);
            }

            // Create the user
            logger.LogInformation("User with Email={Email} not found, creating the new user", email);

            string firstname = externalLoginInfo.Principal.FindFirstValue(ClaimTypes.GivenName) ?? string.Empty;
            string lastname = externalLoginInfo.Principal.FindFirstValue(ClaimTypes.Surname) ?? string.Empty;

            ApplicationUser newuser = new ApplicationUser()
            {
                Email = email,
                UserName = email,
                FullName = string.Concat(firstname, " ", lastname),
                EmailConfirmed = true,
                CreatedAt = DateTimeOffset.UtcNow,
            };

            IdentityResult newUserResult = await userManager.CreateAsync(newuser);
            if (newUserResult.Succeeded)
            {
                logger.LogInformation("User with Email={Email} created", newuser.Email);

                // Map the External login with the newly created user
                IdentityResult loginResult = await userManager.AddLoginAsync(newuser, externalLoginInfo);

                if (loginResult.Succeeded)
                {
                    logger.LogInformation("User with email={Email} added to login with the External Login Provider for {Provider} with ProviderKey={ProviderKey}", newuser.Email, externalLoginInfo.LoginProvider, externalLoginInfo.ProviderKey);

                    logger.LogInformation("Adding the {Email} user to the Roles and Claims", newuser.Email);

                    // Assigning the roles to the newly created user
                    IdentityResult roleAssignResult = await userManager.AddToRoleAsync(newuser, RoleNames.User);
                    if (!roleAssignResult.Succeeded)
                    {
                        logger.LogInformation("Failed to Assign the Role User to the User={Email}", newuser.Email);
                        return (roleAssignResult, newuser);
                    }

                    // Assign the claim to the user role
                    Claim createNoteClaim = new Claim(ClaimNameTypes.Permission, ClaimValues.CreateNote);
                    Claim exportNoteClaim = new Claim(ClaimNameTypes.Permission, ClaimValues.ExportNotes);
                    IdentityResult claimAddResult = await userManager.AddClaimsAsync(newuser, [createNoteClaim, exportNoteClaim]);
                    if (!claimAddResult.Succeeded)
                    {
                        logger.LogInformation("Failed to add the CreateNote claim to the User={UserId} Errors={Errors}", newuser.Id, claimAddResult.Errors);
                        return (claimAddResult, newuser);
                    }

                    // send the welcome email
                    await SendWelcomeEmailAsync(newuser);
                }
                else
                {
                    return (loginResult, newuser);
                }
            }
            return (newUserResult, newuser);
        }

        /// <inheritdoc/>
        public async Task<ServiceResult<bool>> ExternalLoginUserAsync()
        {
            logger.LogInformation("Logging the user externally");
            // Get the External login info from the user authenticated
            ExternalLoginInfo? logininfo = await signInManager.GetExternalLoginInfoAsync();

            if (logininfo == null)
            {
                logger.LogError("No external login info found, try again");
                return ServiceResult<bool>.Error("Error occured when loading the external login");
            }

            logger.LogInformation("External login info found for Provider={Provider}", logininfo.LoginProvider);

            // Sign in the user externally
            SignInResult externalLoginSign = await signInManager.ExternalLoginSignInAsync(logininfo.LoginProvider, logininfo.ProviderKey, true);
            logger.LogInformation("Signing the user externally for the ProviderKey={ProviderKey} with Provider={Provider}", logininfo.ProviderKey, logininfo.LoginProvider);

            if (externalLoginSign.Succeeded)
            {
                return ServiceResult<bool>.Ok(true, "User LoggedIn Successfully");
            }

            // not succeeded then the user is not present
            (IdentityResult newUserCreateResult, ApplicationUser? newUser) = await CreateExternalUserAsync(logininfo);
            if (!newUserCreateResult.Succeeded || newUser == null)
            {
                logger.LogInformation("Failed to create the external login");
                return ServiceResult<bool>.Error("Failed to create the external login");
            }

            logger.LogInformation("Signing the User {Email} for using the application", newUser.Email);
            // Signin the newly created user
            await signInManager.SignInAsync(newUser, true);
            return ServiceResult<bool>.Ok(true, "User Created and LoggedIn Successfully");
        }
        #endregion
    }
}
