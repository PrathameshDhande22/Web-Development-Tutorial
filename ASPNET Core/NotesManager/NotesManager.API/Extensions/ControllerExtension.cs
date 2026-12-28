using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using NotesManager.Domain.Models;

namespace NotesManager.API.Extensions
{
    public static class ControllerExtension
    {
        public static BadRequestObjectResult MapModelStateError(this ControllerBase controller, ModelStateDictionary modelState, string message)
        {
            if (modelState.ErrorCount > 0)
            {
                return controller.BadRequest(new ApiResponse(false, message));
            }

            var errors = modelState.ToDictionary(
                                err => err.Key,
                                err => err.Value?.Errors.Select(err => err.ErrorMessage).ToList()
                            );

            if (errors == null)
            {
                return controller.BadRequest(new ApiResponse(false, message));
            }

            return controller.BadRequest(new ApiResponseError<Dictionary<string, List<string>>>(message, errors));
        }
    }
}
