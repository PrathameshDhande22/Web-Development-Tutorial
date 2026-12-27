using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using NotesManager.Domain.Configurations;
using NotesManager.Domain.Models;
using System.Net.Mime;

namespace NotesManager.API.Controllers
{
    [Route("api/[action]")] // Specifying directly the route template as the action
    [ApiController]
    public class HomeController : ControllerBase
    {
        // injecting the services inside the controller
        private readonly ReCaptchaSettings _reCaptchaSettings;
        private readonly ILogger<HomeController> logger;

        public HomeController(IOptionsMonitor<ReCaptchaSettings> reCaptchaMonitor, ILogger<HomeController> logger)
        {
            // Reading the settings from the options monitor
            this._reCaptchaSettings = reCaptchaMonitor.CurrentValue;
            this.logger = logger;
        }

        /// <summary>
        /// Recaptcha site key for client to verify the Challenge Token
        /// </summary>
        /// <remarks>Responds with 400 when no reCAPTCHA key is configured in appsettings.</remarks>
        [HttpGet]
        [ResponseCache(Duration = 1000, Location = ResponseCacheLocation.Any)] // Caching the data 
        [ProducesResponseType<ApiResponse<string>>(StatusCodes.Status200OK, MediaTypeNames.Application.Json, Description = "Successfully fetched the ReCaptcha key for verifying the site")] // Define the schema for generating the api docs
        [ProducesResponseType<ApiResponse>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.Json, Description = "When no recaptcha key is configured")]
        [AllowAnonymous]
        public IActionResult ReCaptcha()
        {
            if (_reCaptchaSettings == null)
            {
                logger.LogWarning("ReCaptcha settings not found in the appsettings.json when accessing");
                return BadRequest(new ApiResponse(false, "ReCaptcha settings Missing"));
            }

            logger.LogInformation("Found the reCaptcha key sending the sitekey for verifying the request");
            return Ok(new ApiResponse<string>(true, "Recaptcha public key", _reCaptchaSettings.SiteKey));
        }
    }
}
