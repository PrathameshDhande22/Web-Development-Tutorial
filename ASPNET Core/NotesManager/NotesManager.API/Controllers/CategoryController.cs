using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NotesManager.Abstractions.Services;
using NotesManager.Domain.DTO.Category;
using NotesManager.Domain.Models;
using System.Net.Mime;

namespace NotesManager.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CategoryController : ControllerBase
    {
        private readonly ILogger<CategoryController> logger;
        private readonly ICategoryService categoryService;

        public CategoryController(ILogger<CategoryController> logger, ICategoryService categoryService)
        {
            this.categoryService = categoryService;
            this.logger = logger;
        }

        [Authorize]
        [HttpGet("")]
        [ProducesResponseType<ApiResponse<List<CategoryDTO>>>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
        public async Task<IActionResult> Categories(CancellationToken cancellationToken = default)
        {
            List<CategoryDTO> categories = await categoryService.GetCategoriesAsync(cancellationToken);
            return Ok(new ApiResponse<List<CategoryDTO>>(true, "Categories", categories));
        }

    }
}
