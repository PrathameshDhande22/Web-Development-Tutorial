using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NotesManager.Domain.Constants;
using NotesManager.Domain.DTO.Category;
using NotesManager.Domain.DTO.User;
using NotesManager.Domain.Models;
using NotesManager.Domain.Models.Admin;
using NotesManager.Domain.Models.Category;
using NotesManager.MVC.Filters;
using NotesManager.Services;
using NotesManager.Services.Interfaces;

namespace NotesManager.MVC.Controllers
{
    [Area("Admin")] // Attribute tells that these controller belongs to the Admin Area
    [TypeFilter<NoIndexFilter>()] // Using the typefilter as our filter is not an attribute
    [Authorize(Roles = Domain.Constants.RoleNames.Admin)] // Specifying these controller must have Admin Role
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
        public async Task<IActionResult> Index()
        {
            PaginatedResponse<UserDTO> recentUsers = await userService.GetUsersAsync(new()
            {
                PageSize = 5,
                Page = 1
            });

            return View(recentUsers.Data);
        }

        #endregion

        #region Category
        [HttpGet]
        public async Task<IActionResult> Category()
        {
            try
            {
                // Fetch the category and assign it to the viewbag
                List<CategoryNotesDTO> categories = await categoryService.GetCategoriesNotesAsync();
                ViewBag.Categories = categories;
                return View(new CreateCategory());
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error Occured when getting the categories");
                TempData["Error"] = "Error Occured. Try again later";
                return View(new List<CategoryDTO>());
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Category(CreateCategory category)
        {
            try
            {
                // Fetch the category and assign it to the viewbag
                List<CategoryNotesDTO> categories = await categoryService.GetCategoriesNotesAsync();
                ViewBag.Categories = categories;

                if (ModelState.IsValid)
                {
                    CategoryDTO newlyCreatedCategory = await categoryService.CreateAsync(category);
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
                return View(category);
            }
        }

        // Action method for Remote validation
        [HttpGet, HttpPost]
        public async Task<JsonResult> IsCategoryAvailable(string Name, int? Id = null)
        {
            try
            {
                bool categoryExists = await categoryService.CategoryExists(Name, Id);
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
        public async Task<IActionResult> Category(int id)
        {
            ServiceResult<bool> results = await categoryService.DeleteCategoryAsync(id);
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
        public async Task<IActionResult> UpdateCategory(UpdateCategory category)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Invalid Category Details";
                return RedirectToAction(nameof(Category));
            }
            ServiceResult<bool> results = await categoryService.UpdateCategoryAsync(category);

            TempData[results.Success ? "Success" : "Error"] = results.Success ? "Category updated successfully" : "Failed to update the category";
            return RedirectToAction(nameof(Category));
        }
        #endregion

        #region User Management
        [HttpGet]
        public async Task<IActionResult> Users([FromQuery] UserSearchQuery query)
        {
            PaginatedResponse<UserDTO> users = await userService.GetUsersAsync(query);

            UserListViewModel viewModel = new()
            {
                Users = users,
                SearchQuery = query
            };
            return View(viewModel);
        }

        [ActionName("User")] // Specifying the different action name for the route
        [HttpGet]
        public async Task<IActionResult> UserDetails(int id)
        {
            UserClaimsDTO? user = await userService.GetUserByIdAsync(id);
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

