using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NotesManager.Abstractions.Services;
using NotesManager.Domain.Models;
using NotesManager.Domain.Models.Auth;
using NotesManager.Domain.Response;
using System.Net.Mime;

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

        public AuthController(ILogger<AuthController> logger, IAuthService authService, IValidator<RegisterUser> validator)
        {
            this.logger = logger;
            this.validator = validator;
            this.authService = authService;
        }

        /// <summary>
        /// Create Account
        /// </summary>
        /// <param name="registerUser"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        [HttpPost("register")]
        [AllowAnonymous]
        [Produces<ApiResponse>()] // Specifying that these api produces these response
        [ProducesResponseType<ApiResponse<UserRegisteredResponse>>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
        [ProducesResponseType<ApiResponseError<Dictionary<string, List<string>>>>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.Json)]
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

        [HttpPost("login")]
        [AllowAnonymous]
        [ProducesResponseType<ApiResponse<UserTokenResponse>>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
        [ProducesResponseType<ApiResponseError<string>>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.Json)]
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
    }
}
