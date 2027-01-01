using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NotesManager.Abstractions.Services;
using NotesManager.Domain.Constants;
using NotesManager.Domain.DTO.Category;
using NotesManager.Domain.Models;
using System.Net.Mime;

namespace NotesManager.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = RoleNames.Admin)] // Adding the authorization for the role as admin
    public class AdminController : ControllerBase
    {
        private readonly ILogger<AdminController> logger;
        private readonly ICategoryService categoryService;

        public AdminController(ILogger<AdminController> logger, ICategoryService categoryService)
        {
            this.logger = logger;
            this.categoryService = categoryService;
        }
    }
}
