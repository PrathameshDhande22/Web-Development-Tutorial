using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NotesManager.Abstractions.Services;
using NotesManager.Domain.Constants;
using NotesManager.Domain.Models.Account;
using NotesManager.Domain.Response;
using NotesManager.MVC.Filters;
using System.Security.Claims;

namespace NotesManager.MVC.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        private readonly ILogger<AccountController> logger;
        private readonly IUserService userService;
        private readonly IAuthService authService;
        private readonly INoteService noteService;

        public AccountController(ILogger<AccountController> logger, IUserService userService, IAuthService authService, INoteService noteService)
        {
            this.logger = logger;
            this.userService = userService;
            this.authService = authService;
            this.noteService = noteService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            // Get the current User id 
            int id = GetCurrentUserId();
            if (id == 0)
            {
                logger.LogWarning("User ID not found in claims");
                return Unauthorized();
            }

            // Fetch the user details
            AccountUpdate? user = await userService.GetProfileAsync(id, cancellationToken);

            if (user == null)
            {
                logger.LogWarning("User not found");
                return NotFound();
            }

            AccountViewModel viewmodel = new AccountViewModel()
            {
                AccountUpdate = user,
                ChangePassword = new ChangePasswordModel() { HasPassword = user.HasPassword }
            };

            return View(viewmodel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(AccountUpdate accountupdate, CancellationToken cancellationToken)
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
            AccountUpdate? profile = await userService.GetProfileAsync(id, cancellationToken);
            if (profile == null) return NotFound();
            profile.FullName = accountupdate.FullName;

            AccountViewModel viewmodel = new()
            {
                AccountUpdate = profile,
                ChangePassword = new ChangePasswordModel()
                {
                    HasPassword = profile.HasPassword
                }
            };

            return View("Index", viewmodel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordModel changePassword, CancellationToken cancellationToken)
        {
            int id = GetCurrentUserId();

            // Remove the Error from the Model State
            if (string.IsNullOrWhiteSpace(changePassword.CurrentPassword))
            {
                bool HasPassword = await authService.UserHasPasswordAsync(id);
                if (!HasPassword)
                {
                    ModelState.Remove(nameof(changePassword.CurrentPassword));
                }
                else
                {
                    logger.LogWarning("User contains the Password but still not provided For UserId={UserId}", id);
                }
            }

            // Check Model State
            if (ModelState.IsValid)
            {
                // Perform the Change Password
                IdentityResult? result = await authService.ChangePasswordAsync(id, changePassword);
                if (result == null) return NotFound();

                if (result.Succeeded)
                {
                    TempData["Info"] = "Password Changed Successfully";
                    return RedirectToAction(nameof(Index));
                }

                // Fill ModelState with Errors
                result.Errors.ToList().ForEach(e => ModelState.AddModelError(e.Code, e.Description));
            }

            AccountUpdate userProfile = await userService.GetProfileAsync(id, cancellationToken) ?? new AccountUpdate();
            changePassword.HasPassword = true;

            AccountViewModel viewmodel = new()
            {
                AccountUpdate = userProfile,
                ChangePassword = changePassword
            };

            return View("Index", viewmodel);
        }

        [HttpGet]
        [TypeFilter<ApiExceptionFilter>]
        [Authorize(Policy = PolicyNames.Export)] // Specifying the policy name 
        public async Task<IActionResult> Export(CancellationToken cancellationToken)
        {
            // TODO: Work on these to send the file via queue or accept and process later in the background
            ServiceResult<FileAttachment> fileresult = await noteService.ExportUserNotesAsync(cancellationToken);
            if (fileresult.ErrorOccured)
            {
                return BadRequest(new
                {
                    message = fileresult.Message,
                    status = false
                });
            }
            else if (fileresult.Success)
            {
                fileresult.Data.stream.Position = 0;
                return File(fileresult.Data!.stream, fileresult.Data!.ContentType, fileresult.Data.filename);
            }
            return BadRequest(new
            {
                message = fileresult.Message,
                status = false
            });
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
