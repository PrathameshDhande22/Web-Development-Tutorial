using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using NotesManager.Domain.Configurations;
using NotesManager.Domain.Models;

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

        [HttpGet]
        public IActionResult ReCaptchaKey()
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
