using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NotesManager.Abstractions.Services;
using NotesManager.API.Extensions;
using NotesManager.Domain.Enums;
using NotesManager.Domain.Models;
using NotesManager.Domain.Models.Auth;
using NotesManager.Domain.Response;
using System.Net.Mime;
using System.Threading.Tasks;

namespace NotesManager.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        // Injecting the services inside the api controller
        private readonly ILogger<AuthController> logger;
        private readonly IAuthService authService;
        private readonly IValidator<RegisterUser> validator;
        private readonly IAuthTokenService authTokenService;

        public AuthController(ILogger<AuthController> logger, IAuthService authService, IValidator<RegisterUser> validator, IAuthTokenService authTokenService)
        {
            this.logger = logger;
            this.validator = validator;
            this.authService = authService;
            this.authTokenService = authTokenService;
        }

        /// <summary>
        /// Create Account
        /// </summary>
        /// <remarks>
        /// Registers a new user and sends a verification email. The email must be verified before the user can log in.
        ///
        /// Password rules:
        /// - 8 to 40 characters
        /// - At least one uppercase letter, one lowercase letter, one number and one symbol
        /// </remarks>
        /// <param name="cancellationToken">Token to cancel the request</param>
        /// <param name="registerUser">Full name, email and password of the new account</param>
        /// <returns>The registered user's name and email, or the validation errors</returns>
        [HttpPost("register")]
        [AllowAnonymous]
        [Consumes(MediaTypeNames.Application.Json)]
        [Produces<ApiResponse>()] // Specifying that these api produces these response
        [ProducesResponseType<ApiResponse<UserRegisteredResponse>>(StatusCodes.Status200OK, MediaTypeNames.Application.Json, Description = "User registered and verification email sent")]
        [ProducesResponseType<ApiResponseError<Dictionary<string, List<string>>>>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.Json, Description = "Validation failed or the user could not be created")]
        public async Task<IActionResult> RegisterAsync([FromBody] RegisterUser registerUser, CancellationToken cancellationToken = default)
        {
            logger.LogDebug("Hit the Register endpoint for the Email={Email}", registerUser.Email);

            ValidationResult result = await validator.ValidateAsync(registerUser, cancellationToken);
            if (result.IsValid)
            {
                logger.LogDebug("Register model is valid for email={Email}", registerUser.Email);

                IdentityResult registrationResult = await authService.RegisterAsync(registerUser);
                if (registrationResult.Succeeded)
                {
                    logger.LogDebug("User created with Email={Email}", registerUser.Email);

                    // Send the ok message
                    return Ok(new ApiResponse<UserRegisteredResponse>(true, "User registered successfully and sent email verification", new()
                    {
                        Email = registerUser.Email,
                        FullName = registerUser.FullName
                    }));
                }
                logger.LogWarning("Failed to register the user={Email} with Errors={Error}", registerUser.Email, registrationResult.Errors.Select(e => new { e.Code, e.Description }).ToList());

                // Map Identity Error to Dictionary
                ApiResponseError<Dictionary<string, List<string>>> errorResponse = new("Failed to register the user", registrationResult.Errors
                    .GroupBy(e => e.Code)
                    .ToDictionary(
                        group => group.Key,
                        ele => ele.Select(e => e.Description).ToList())
                    );

                // Bad request as the 400 Status code
                return BadRequest(errorResponse);
            }

            // Convert Fluent Validation Errors to Dictionary
            Dictionary<string, List<string>> modelErrors = result.Errors
                .Select(e => new { e.PropertyName, e.ErrorMessage })
                .GroupBy(e => e.PropertyName)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(g => g.ErrorMessage).ToList()
                 );

            logger.LogDebug("Model validation failed while registering the user Error={Error}", modelErrors);

            // Return the Badrequest action method
            return BadRequest(new ApiResponseError<Dictionary<string, List<string>>>("Validation Error", modelErrors));
        }

        /// <summary>
        /// Login user
        /// </summary>
        /// <remarks>
        /// Checks the email and password, then issues an access token and a refresh token.
        ///
        /// If the email is not verified yet, a new verification email is sent and the response is 200 without any tokens.
        /// </remarks>
        /// <param name="cancellationToken">Token to cancel the request</param>
        /// <param name="loginuser">Email and password of the account</param>
        /// <returns>The access token and refresh token, or the reason the login failed</returns>
        [HttpPost("login")]
        [AllowAnonymous]
        [Consumes(MediaTypeNames.Application.Json)]
        [ProducesResponseType<ApiResponse<UserTokenResponse>>(StatusCodes.Status200OK, MediaTypeNames.Application.Json, Description = "Login successful, or the email still needs to be verified (no tokens)")]
        [ProducesResponseType<ApiResponseError<string>>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.Json, Description = "Invalid request, incorrect email or password, or the account is locked")]
        [ProducesErrorResponseType(typeof(ProblemDetails))]
        public async Task<IActionResult> LoginAsync([FromBody] LoginUser loginuser, CancellationToken cancellationToken = default)
        {
            // Validate the model using Model State
            if (ModelState.IsValid)
            {
                ServiceResult<UserTokenResponse>? loginResult = await authService.LoginUserAsync(loginuser.Email, loginuser.Password, cancellationToken);

                if (loginResult == null)
                {
                    return Ok(new ApiResponse(true, "Verify the email first"));
                }
                else if (loginResult.Success)
                {
                    return Ok(new ApiResponse<UserTokenResponse>(true, loginResult.Message!, loginResult.Data!));
                }

                return BadRequest(new ApiResponseError<string>("Failed to Login", loginResult.Message!));
            }

            // Model state errors sending using the problem details
            return ValidationProblem(ModelState);
        }

        [HttpPost("verify")]
        [AllowAnonymous]
        [ProducesResponseType<ApiResponse>(StatusCodes.Status404NotFound, MediaTypeNames.Application.Json)]
        [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
        [ProducesResponseType<ApiResponseError<Dictionary<string, List<string>>>>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.Json)]
        public async Task<IActionResult> VerifyAccount([FromQuery] VerifyAccount verifyAccount, CancellationToken cancellationToken = default)
        {
            if (ModelState.IsValid)
            {
                logger.LogDebug("Verifying the email verification token for the UserId={UserId}", verifyAccount.Id);
                ServiceResult<bool>? confirmationResult = await authService.ConfirmAccountAsync(verifyAccount.Id, verifyAccount.Token);

                if (confirmationResult == null)
                {
                    return NotFound(new ApiResponse(false, "User not found for the provided id"));
                }
                else if (confirmationResult.Success)
                {
                    return Ok(new ApiResponse(true, "User email verified successfully"));
                }
                return BadRequest(new ApiResponse(false, confirmationResult.Message!));
            }
            return this.MapModelStateError(ModelState, "Incorrect values provided");
        }

        [HttpPost("resend")]
        [AllowAnonymous]
        [Consumes(MediaTypeNames.Application.Json)]
        [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
        [ProducesResponseType<ApiResponse>(StatusCodes.Status404NotFound, MediaTypeNames.Application.Json)]
        [ProducesErrorResponseType(typeof(ApiResponseError<Dictionary<string, List<string>>>))]
        public async Task<IActionResult> ResendVerification([FromBody] ResendVerificationRequest resendrequest, CancellationToken cancellationToken = default)
        {
            logger.LogDebug("Resend the email verification for the User={Email}", resendrequest.Email);
            if (ModelState.IsValid)
            {
                ServiceResult<bool> resendResult = await authService.ResendEmailVerificationAsync(resendrequest.Email, cancellationToken);
                if (resendResult.Success)
                {
                    return Ok(new ApiResponse(true, resendResult.Message ?? "Email verification sent"));
                }
                return resendResult.ErrorOccured ?
                    NotFound(new ApiResponse(false, resendResult.Message ?? string.Empty)) :
                    BadRequest(new ApiResponse(false, resendResult.Message ?? string.Empty));
            }
            return this.MapModelStateError(ModelState, "");
        }

        [HttpPost("refresh")]
        [AllowAnonymous]
        [Consumes(MediaTypeNames.Application.Json)]
        [ProducesResponseType<ApiResponse<UserTokenResponse>>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
        [ProducesErrorResponseType(typeof(ApiResponse))]
        [ProducesResponseType<ApiResponse>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.Json)]
        [ProducesResponseType<ApiResponse>(StatusCodes.Status401Unauthorized, MediaTypeNames.Application.Json)]
        [ProducesResponseType<ApiResponseError<Dictionary<string, List<string>>>>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.Json)]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest refreshTokenRequest, CancellationToken cancellationToken = default)
        {
            if (ModelState.IsValid)
            {
                // Refresh the token
                logger.LogDebug("refresh token request recieved");

                ServiceResult<UserTokenResponse> refreshtokenResult = await authTokenService.RefreshTokenAsync(refreshTokenRequest.Token, cancellationToken);

                if (refreshtokenResult.Success && refreshtokenResult.Status == ServiceStatus.Success)
                {
                    return Ok(new ApiResponse<UserTokenResponse>(true, refreshtokenResult.Message ?? string.Empty, refreshtokenResult.Data!));
                }
                else if (refreshtokenResult.Status == ServiceStatus.Conflict)
                {
                    return Conflict(new ApiResponse(false, refreshtokenResult.Message ?? "Refresh token already processed"));
                }
                else if (refreshtokenResult.Status == ServiceStatus.ValidationError)
                {
                    return Unauthorized(new ApiResponse(false, refreshtokenResult.Message ?? "Invalid refresh token"));
                }

                logger.LogCritical("Error occured when refreshing the token");
                return StatusCode(StatusCodes.Status500InternalServerError, new ApiResponse(false, refreshtokenResult.Message ?? "Failed to refresh the token"));
            }
            return this.MapModelStateError(ModelState, string.Empty);
        }

        [Authorize] // Adding the authorize attribute for the endpoint
        [HttpPost("logout")]
        [Consumes(MediaTypeNames.Application.Json)]
        [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
        [ProducesResponseType<ApiResponse>(StatusCodes.Status500InternalServerError, MediaTypeNames.Application.Json)]
        [ProducesResponseType<ApiResponse>(StatusCodes.Status401Unauthorized, MediaTypeNames.Application.Json)]
        [ProducesResponseType<ApiResponse<Dictionary<string, List<string>>>>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.Json)]
        public async Task<IActionResult> LogOut([FromBody] LogoutRequest logoutReq, CancellationToken cancellationToken = default)
        {
            logger.LogDebug("Logging out the user");
            if (ModelState.IsValid)
            {
                ServiceResult<bool> revokedResult = await authTokenService.RevokeUserAsync(logoutReq.RefreshToken, cancellationToken);

                if (revokedResult.Success && revokedResult.Status == ServiceStatus.Success)
                {
                    return Ok(new ApiResponse(true, "Logged out user successfully"));
                }
                else if (revokedResult.ErrorOccured || revokedResult.Status == ServiceStatus.Error)
                {
                    return StatusCode(StatusCodes.Status500InternalServerError, revokedResult.Message);
                }
                return Unauthorized(new ApiResponse(false, revokedResult.Message ?? "Refresh token is invalid"));
            }
            return this.MapModelStateError(ModelState, "Validation Failed");
        }

    }
}
