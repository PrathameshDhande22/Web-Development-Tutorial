using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NotesManager.Abstractions.Services;
using NotesManager.Domain.Models.Auth;
using NotesManager.Domain.Response;
using NotesManager.MVC.Filters;

namespace NotesManager.MVC.Controllers
{
    [Route("[action]")] // Specifies that the route for this controller will be based on the action name
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)] // Auth pages depend on auth state; never cache them
    public class AuthController : Controller
    {
        // injected using the validator
        private IValidator<RegisterUser> _validator;
        private readonly IAuthService _authService;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            IValidator<RegisterUser> validator,
            IAuthService authService,
            ILogger<AuthController> logger
        )
        {
            this._validator = validator;
            this._authService = authService;
            this._logger = logger;
        }

        #region Login
        [HttpGet]
        [RedirectAuthenticatedUser] // using the custom Authorization filter
        public IActionResult Login()
        {
            return View(new LoginUser());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RedirectAuthenticatedUser]
        [ValidateReCaptchaToken] // Custom Async Filter
        public async Task<IActionResult> Login(LoginUser loginUser)
        {
            if (ModelState.IsValid)
            {
                Microsoft.AspNetCore.Identity.SignInResult result = await _authService.LoginUserAsync(loginUser);

                // User is signed Correctly but need to verify the email
                if (result.IsNotAllowed)
                {
                    TempData["Info"] = "Email verification link sent";
                    return View(new LoginUser());
                }
                else if (result.Succeeded)
                {
                    return RedirectToAction("Index", "Notes");
                }
                else if (result.IsLockedOut)
                {
                    ModelState.AddModelError(string.Empty, "Too many failed attempts. Try again in a few minutes");
                    return View(new LoginUser());
                }

                ModelState.AddModelError(string.Empty, "Incorrect Email or Password");
            }
            return View(new LoginUser());
        }
        #endregion

        #region Register User
        [HttpGet]
        [RedirectAuthenticatedUser]
        public IActionResult Register()
        {
            return View(new RegisterUser());
        }

        // Action method with Fluent Validation
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RedirectAuthenticatedUser]
        [ValidateReCaptchaToken]
        public async Task<IActionResult> Register(RegisterUser registeruser)
        {
            // using the Validator by injected
            var result = await _validator.ValidateAsync(registeruser);
            if (result.IsValid)
            {
                _logger.LogInformation("Register user model is validated and registering the user");

                // Call the auth service for the registration
                IdentityResult registerResult = await _authService.RegisterAsync(registeruser);
                if (registerResult.Succeeded)
                {
                    _logger.LogInformation("Account created for the Email={Email} Verify the Account from the Email Sent", registeruser.Email);

                    TempData["Success"] = "Account created, Verify the account sent to your email address";
                    return View(new RegisterUser());
                }

                // Add the errors in the Model State
                registerResult.Errors.ToList().ForEach(err => ModelState.AddModelError(string.IsNullOrWhiteSpace(err.Code) ? "" : err.Code, err.Description));
            }

            // Fluent Validation Errors
            result.Errors.ForEach(err => ModelState.AddModelError(err.PropertyName, err.ErrorMessage));

            return View(registeruser);
        }
        #endregion

        #region Verify Account
        [HttpGet]
        [RedirectAuthenticatedUser]
        public async Task<IActionResult> VerifyAccount([FromQuery] VerifyAccount verifyAcc)
        {
            _logger.LogInformation("Verifying the Account for the UserId={Id}", verifyAcc.Id);

            if (ModelState.IsValid)
            {
                ServiceResult<bool>? result = await _authService.ConfirmAccountAsync(verifyAcc.Id, verifyAcc.Token);
                if (result == null)
                {
                    return NotFound();
                }
                else if (!result.Success)
                {
                    verifyAcc.IsVerified = false;
                    verifyAcc.Message = result.Message ?? string.Empty;
                }
                else
                {
                    verifyAcc.IsVerified = true;
                    verifyAcc.Message = result.Message ?? string.Empty;
                }
                return View(verifyAcc);
            }

            verifyAcc.IsVerified = false;
            return View(verifyAcc);
        }
        #endregion

        #region Forgot Password
        [HttpGet]
        [RedirectAuthenticatedUser]
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RedirectAuthenticatedUser]
        [ValidateReCaptchaToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                ServiceResult<bool> result = await _authService.ResetPasswordAsync(model.Email);
                if (result.Success)
                {
                    model.ResetLinkSent = true;
                }
                else
                {
                    TempData["Error"] = result.Message;
                }
            }
            return View(model);
        }
        #endregion

        #region Reset Password
        [HttpGet]
        [RedirectAuthenticatedUser]
        public async Task<IActionResult> ResetPassword(UserResetPassword resetPassword)
        {
            ServiceResult<bool> result = await _authService.VerifyResetPasswordTokenAsync(resetPassword.UserId, resetPassword.Token);

            if (!result.Success)
            {
                ViewData["Message"] = result.Message;
            }

            return View(new ResetPasswordViewModel());
        }

        [HttpPost]
        [RedirectAuthenticatedUser]
        [ValidateAntiForgeryToken]
        [ValidateReCaptchaToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            ServiceResult<bool> result = await _authService.ResetPasswordAsync(model);
            if (result.Success)
            {
                TempData["Success"] = result.Message;
                return RedirectToAction(nameof(Login));
            }

            TempData["Error"] = result.Message;
            return View(model);
        }
        #endregion

        #region SignOut
        [HttpPost]
        [Authorize] // Attribute specifies must be authenticated to perform these operation
        public async Task<IActionResult> LogOut()
        {
            await _authService.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }
        #endregion

        #region External Login
        [HttpPost]
        public IActionResult ExternalLogin(string provider, string? returnUrl = null)
        {
            // Redirect the user to the provided callback
            string? redirectUrl = Url.Action(nameof(ExternalLoginCallback), "Auth", new { returnUrl = returnUrl ?? "/Dashboard" });

            var properties = _authService.ConfigureExternalLogin(provider, redirectUrl ?? string.Empty);

            // Sending the Challenge
            return Challenge(properties, provider);
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> ExternalLoginCallback(string returnUrl = "/Dashboard", string? remoteError = null)
        {
            // Check if there are any remote error
            if (!string.IsNullOrWhiteSpace(remoteError))
            {
                _logger.LogError("Error occured when login callback with Message={RemoteError}", remoteError);
                TempData["Error"] = remoteError;
                return RedirectToAction(nameof(Login));
            }

            ServiceResult<bool> result = await _authService.ExternalLoginUserAsync();
            if (result.ErrorOccured || !result.Success)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Login));
            }

            return LocalRedirect(returnUrl);
        }
        #endregion
    }
}
