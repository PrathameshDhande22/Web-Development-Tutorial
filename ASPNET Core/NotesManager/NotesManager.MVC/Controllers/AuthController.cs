using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NotesManager.Domain.Models.Auth;
using NotesManager.Services.Interfaces;

namespace NotesManager.MVC.Controllers
{
    [Route("[action]")] // Specifies that the route for this controller will be based on the action name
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
        public IActionResult Login()
        {
            return View(new LoginUser());
        }
        #endregion

        #region Register User
        [HttpGet]
        public IActionResult Register()
        {
            return View(new RegisterUser());
        }

        // Action method with Fluent Validation
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterUser registeruser)
        {
            // using the Validator by injected
            var result = _validator.Validate(registeruser);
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
                registerResult.Errors.ToList().ForEach(err => ModelState.AddModelError(err.Code, err.Description));
            }

            result.Errors.ForEach(err => ModelState.AddModelError(err.PropertyName, err.ErrorMessage));

            return View(registeruser);
        }
        #endregion

        #region Forgot Password
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordViewModel());
        }

        [HttpPost]
        public IActionResult ForgotPassword(ForgotPasswordViewModel model)
        {
            return View(model);
        }
        #endregion

        #region Reset Password
        [HttpGet]
        public IActionResult ResetPassword()
        {
            return View(new ResetPasswordViewModel());
        }

        [HttpPost]
        public IActionResult ResetPassword(ResetPasswordViewModel model)
        {
            return View(model);
        }
        #endregion
    }
}
