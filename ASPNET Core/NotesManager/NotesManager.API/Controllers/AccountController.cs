using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NotesManager.Abstractions.Services;
using NotesManager.Domain.DTO.User;
using NotesManager.Domain.Models;
using System.Net.Mime;

namespace NotesManager.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AccountController : ControllerBase
    {
        private readonly ILogger<AccountController> logger;
        private readonly IUserService userService;
        private readonly ICurrentUserService currentUserService;

        public AccountController(ILogger<AccountController> logger, IUserService userService, ICurrentUserService currentUserService)
        {
            this.logger = logger;
            this.userService = userService;
            this.currentUserService = currentUserService;
        }

        [Authorize]
        [HttpGet("me")]
        [ProducesResponseType<ApiResponse<UserDTO>>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
        [ProducesErrorResponseType(typeof(ApiResponseError<string>))]
        [ProducesResponseType<ApiResponseError<string>>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.Json)]]
        public async Task<IActionResult> Me(CancellationToken cancellationToken = default)
        {
            UserDTO? user = await userService.GetProfileAsync(currentUserService.UserId, cancellationToken);
            if (user == null)
            {
                return NotFound(new ApiResponseError<string>("User does not exists", "User not found"));
            }
            return Ok(new ApiResponse<UserDTO>(true, "User details found successfully", user));
        }
    }
}
