using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NotesManager.Domain.Models.Account;
using NotesManager.Services;
using NotesManager.Services.Interfaces;
using System.Security.Claims;
using System.Threading.Tasks;

namespace NotesManager.MVC.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        private readonly ILogger<AccountController> logger;
        private readonly IUserService userService;

        public AccountController(ILogger<AccountController> logger, IUserService userService)
        {
            this.logger = logger;
            this.userService = userService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // Get the current User id 
            int id = GetCurrentUserId();
            if (id == 0)
            {
                logger.LogWarning("User ID not found in claims");
                return Unauthorized();
            }

            // Fetch the user details
            AccountUpdate? user = await userService.GetProfileAsync(id);

            if (user == null)
            {
                logger.LogWarning("User not found");
                return NotFound();
            }

            AccountViewModel viewmodel = new AccountViewModel()
            {
                AccountUpdate = user,
                ChangePassword = new ChangePasswordModel()
            };

            return View(viewmodel);
        }

        [HttpPost]
        public async Task<IActionResult> Index(AccountUpdate accountupdate)
        {
            int id = GetCurrentUserId();

            // Check model state
            if (ModelState.IsValid)
            {
                // Perform the Update operation
                ServiceResult<bool>? result = await userService.UpdateAsync(id, accountupdate);

                if (result == null) return NotFound();

                TempData[result.ErrorOccured ? "Error" : "Info"] = result.Message;

                return RedirectToAction(nameof(Index));
            }

            // Load Account Profile Again
            AccountUpdate? profile = await userService.GetProfileAsync(id);
            if (profile == null) return NotFound();
            profile.FullName = accountupdate.FullName;

            AccountViewModel viewmodel = new()
            {
                AccountUpdate = profile,
                ChangePassword = new ChangePasswordModel()
            };

            return View(viewmodel);
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(ChangePasswordModel changePassword)
        {
            int id = GetCurrentUserId();

            if (ModelState.IsValid)
            {
                return RedirectToAction(nameof(Index));
            }

            AccountViewModel viewmodel = new()
            {
                AccountUpdate = await userService.GetProfileAsync(id) ?? new AccountUpdate(),
                ChangePassword = changePassword
            };

            return View("Index", viewmodel);
        }

        #region Private Helper Methods
        [NonAction] // This attribute indicates that this method is not an action method
        private int GetCurrentUserId()
        {
            string? useridstring = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(useridstring, out int userid))
            {
                return userid;
            }
            return 0;
        }
        #endregion
    }
}
