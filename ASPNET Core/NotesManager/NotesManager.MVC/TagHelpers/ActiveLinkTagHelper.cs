using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace NotesManager.MVC.TagHelpers
{
    // Creating the tag helper to apply on existing tag
    [HtmlTargetElement("a", Attributes = "active-controller")]
    public class ActiveLinkTagHelper : TagHelper
    {
        // attributes
        [HtmlAttributeName("active-controller")]
        public string Controller { get; set; } = string.Empty;

        [HtmlAttributeName("active-actions")]
        public string? Actions { get; set; }

        [HtmlAttributeName("active-class")]
        public string ActiveClass { get; set; } = "header-link-active";

        // In Tag Helper getting the access to the View Context
        [ViewContext]
        [HtmlAttributeNotBound]
        public ViewContext ViewContext { get; set; } = default!;

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            // Getting the current Controller and action names
            string? currentController = ViewContext.RouteData.Values["controller"]?.ToString();
            string? currentAction = ViewContext.RouteData.Values["action"]?.ToString();

            bool controllerMatches = string.Equals(
            currentController,
            Controller,
            StringComparison.OrdinalIgnoreCase);

            bool actionMatches = string.IsNullOrWhiteSpace(Actions) ||
                Actions.Split(',', StringSplitOptions.TrimEntries)
                    .Contains(currentAction, StringComparer.OrdinalIgnoreCase);

            if (controllerMatches && actionMatches)
            {
                var existingClass = output.Attributes["class"]?.Value?.ToString();

                output.Attributes.SetAttribute(
                    "class",
                    string.IsNullOrWhiteSpace(existingClass)
                        ? ActiveClass
                        : $"{existingClass} {ActiveClass}");
            }

            output.Attributes.RemoveAll("active-controller");
            output.Attributes.RemoveAll("active-actions");
            output.Attributes.RemoveAll("active-class");
        }
    }
}
