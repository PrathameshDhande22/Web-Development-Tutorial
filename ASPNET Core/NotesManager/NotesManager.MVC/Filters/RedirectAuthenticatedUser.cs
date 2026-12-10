using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace NotesManager.MVC.Filters
{
    // Creating the custom Authorization Filter
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public class RedirectAuthenticatedUser : Attribute, IAuthorizationFilter
    {
        // When the user is already authenticated then redirect the user to Different Page
        public void OnAuthorization(AuthorizationFilterContext context)
        {
            if (context.HttpContext.User.Identity?.IsAuthenticated == true)
            {
                context.Result = new RedirectToActionResult("Index", "Home", null);
            }
        }
    }
}
