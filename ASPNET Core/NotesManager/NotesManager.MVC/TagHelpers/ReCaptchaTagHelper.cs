using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using NotesManager.Domain.Configurations;

namespace NotesManager.MVC.TagHelpers
{
    [HtmlTargetElement("recaptcha", TagStructure = TagStructure.NormalOrSelfClosing)]
    public class ReCaptchaTagHelper : TagHelper
    {
        // Injecting the services in TagHelper
        private readonly ReCaptchaSettings reCaptchaSettings;

        [HtmlAttributeName("action")]
        public string Action { get; set; } = string.Empty;

        [HtmlAttributeName("response-field-name")]
        public required string ResponseFieldName { get; set; } = "RecaptchaToken";

        [HtmlAttributeName("on-callback")]
        public string? OnCallback { get; set; }

        public ReCaptchaTagHelper(IOptionsMonitor<ReCaptchaSettings> recaptchaOptions)
        {
            this.reCaptchaSettings = recaptchaOptions.CurrentValue;
        }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            // Creating the div tag
            output.TagMode = TagMode.StartTagAndEndTag;
            output.TagName = "div";

            output.Attributes.Add("class", "cf-turnstile");
            // Setting the site key
            output.Attributes.Add("data-sitekey", reCaptchaSettings.SiteKey);
            output.Attributes.Add("data-action", Action);
            output.Attributes.Add("data-size", "flexible");
            output.Attributes.Add("data-response-field-name", ResponseFieldName);

            if (!string.IsNullOrWhiteSpace(OnCallback))
            {
                output.Attributes.Add("data-callback", OnCallback);
            }
        }
    }
}
