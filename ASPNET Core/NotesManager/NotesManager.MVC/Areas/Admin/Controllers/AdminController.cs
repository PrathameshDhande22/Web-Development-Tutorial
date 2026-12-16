using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NotesManager.Abstractions.Services;
using NotesManager.Domain.Constants;
using NotesManager.Domain.DTO.Category;
using NotesManager.Domain.DTO.User;
using NotesManager.Domain.Models;
using NotesManager.Domain.Models.Admin;
using NotesManager.Domain.Models.Category;
using NotesManager.Domain.Response;
using NotesManager.MVC.Filters;

namespace NotesManager.MVC.Areas.Admin.Controllers
{
    [Area("Admin")] // Attribute tells that these controller belongs to the Admin Area
    [TypeFilter<NoIndexFilter>()] // Using the typefilter as our filter is not an attribute
    [Authorize(Roles = RoleNames.Admin)] // Specifying these controller must have Admin Role
    public class AdminController : Controller
    {
        private ILogger<AdminController> logger;
        private ICategoryService categoryService;
        private readonly IUserService userService;

        public AdminController(
            ILogger<AdminController> logger,
            ICategoryService categoryService,
            IUserService userService
        )
        {
            this.logger = logger;
            this.categoryService = categoryService;
            this.userService = userService;
        }

        #region Dashboard 
        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            PaginatedResponse<UserDTO> recentUsers = await userService.GetUsersAsync(new()
            {
                PageSize = 5,
                Page = 1
            }, cancellationToken);

            return View(recentUsers.Data);
        }

        #endregion

        #region Category
        [HttpGet]
        public async Task<IActionResult> Category(CancellationToken cancellationToken)
        {
            try
            {
                // Fetch the category and assign it to the viewbag
                List<CategoryNotesDTO> categories = await categoryService.GetCategoriesNotesAsync(cancellationToken);
                ViewBag.Categories = categories;
                return View(new CreateCategory());
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error Occured when getting the categories");
                TempData["Error"] = "Error Occured. Try again later";
                // The view's model is CreateCategory and it loops over ViewBag.Categories, so give it both
                ViewBag.Categories = new List<CategoryNotesDTO>();
                return View(new CreateCategory());
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Category(CreateCategory category, CancellationToken cancellationToken)
        {
            try
            {
                // Fetch the category and assign it to the viewbag
                List<CategoryNotesDTO> categories = await categoryService.GetCategoriesNotesAsync(cancellationToken);
                ViewBag.Categories = categories;

                if (ModelState.IsValid)
                {
                    CategoryDTO newlyCreatedCategory = await categoryService.CreateAsync(category, cancellationToken);
                    TempData["Success"] = "New Category added";
                    return RedirectToAction(nameof(Category));
                }
                return View(category);
            }
            // Catch the validation exception here for fluent validation
            catch (ValidationException vex)
            {
                logger.LogError(vex, vex.Message);

                // Add the errors in the model state
                foreach (var err in vex.Errors)
                {
                    ModelState.AddModelError(err.PropertyName, err.ErrorMessage);
                }

                return View(category);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error Occured when getting the categories");
                TempData["Error"] = "Error Occured. Try again later";
                // Loading the categories may be what failed, and the view loops over them
                if (ViewBag.Categories == null)
                {
                    ViewBag.Categories = new List<CategoryNotesDTO>();
                }
                return View(category);
            }
        }

        // Action method for Remote validation
        [HttpGet, HttpPost]
        public async Task<JsonResult> IsCategoryAvailable(string Name, int? Id = null, CancellationToken cancellationToken = default)
        {
            try
            {
                bool categoryExists = await categoryService.CategoryExists(Name, Id, cancellationToken);
                // Return true for Remote validation Success
                return Json(categoryExists ? "The category with this name already exists" : true);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, ex.Message);
                return Json(StatusCode(StatusCodes.Status500InternalServerError, ex.Message));
            }
        }

        [HttpDelete]
        public async Task<IActionResult> Category(int id, CancellationToken cancellationToken)
        {
            ServiceResult<bool> results = await categoryService.DeleteCategoryAsync(id, cancellationToken);
            if (results.Success)
            {
                return Ok(new
                {
                    message = results.Message,
                    success = results.Success,
                    data = results.Data
                });
            }
            else if (results.ErrorOccured)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, results);
            }
            return BadRequest(results);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCategory(UpdateCategory category, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Invalid Category Details";
                return RedirectToAction(nameof(Category));
            }
            ServiceResult<bool> results = await categoryService.UpdateCategoryAsync(category, cancellationToken);

            TempData[results.Success ? "Success" : "Error"] = results.Success ? "Category updated successfully" : "Failed to update the category";
            return RedirectToAction(nameof(Category));
        }
        #endregion

        #region User Management
        [HttpGet]
        public async Task<IActionResult> Users([FromQuery] UserSearchQuery query, CancellationToken cancellationToken)
        {
            PaginatedResponse<UserDTO> users = await userService.GetUsersAsync(query, cancellationToken);

            UserListViewModel viewModel = new()
            {
                Users = users,
                SearchQuery = query
            };
            return View(viewModel);
        }

        [ActionName("User")] // Specifying the different action name for the route
        [HttpGet]
        public async Task<IActionResult> UserDetails(int id, CancellationToken cancellationToken)
        {
            UserClaimsDTO? user = await userService.GetUserByIdAsync(id, cancellationToken);
            if (user == null)
            {
                return NotFound();
            }

            // Claims that can be toggled for the user
            ViewBag.Claims = new[]
            {
                new { Type = "Permission", Value = "CreateNote", Name = "Create Note", Description = "Can create new notes." },
                new {Type="Permission",Value=ClaimValues.ExportNotes,Name="Export notes",Description="Able to export notes to csv"}
            };

            return View("UserDetails", user);
        }

        [HttpPost]
        public async Task<IActionResult> AssignRoles([FromBody] AssignRole assignRole)
        {
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            ServiceResult<bool> result = await userService.AssignRoleToUser(assignRole.UserId, assignRole);
            if (result.ErrorOccured)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, result);
            }
            else if (!result.Success)
            {
                return BadRequest(result);
            }
            else
            {
                return Ok(result);
            }
        }

        [HttpPost]
        [ServiceFilter<ApiExceptionFilter>]
        public async Task<IActionResult> ToggleClaim([FromBody] UserClaimAssign userClaimAssign)
        {
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            IdentityResult claimResult = await userService.ToggleClaimAsync(userClaimAssign.Id, userClaimAssign.ClaimType, userClaimAssign.ClaimValue);

            if (claimResult.Succeeded)
            {
                return Ok(new
                {
                    message = "Claim toggle sucessfully",
                    status = true
                });
            }
            return BadRequest(claimResult.Errors);
        }
        #endregion
    }
}

