using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using NotesManager.Domain.Models;

namespace NotesManager.API.Extensions
{
    // Controller extension methods
    public static class ControllerExtension
    {

        // Extension method for converting the model state error to the appropriate class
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
