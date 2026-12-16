using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using NotesManager.Abstractions.Services;
using NotesManager.Domain.Models.Auth;

namespace NotesManager.MVC.Filters
{
    // Creating these as the typefilter with type as the async filter
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class ValidateReCaptchaToken : TypeFilterAttribute
    {
        public ValidateReCaptchaToken(string fieldname = "RecaptchaToken") : base(typeof(ValidateReCaptchaTokenImpl))
        {
            Arguments = [fieldname];
        }

        // Implementing the Async Action Filter
        private sealed class ValidateReCaptchaTokenImpl : IAsyncActionFilter
        {
            // Injecting the services inside the filters
            private readonly IReCaptchaService reCaptchaSevice;
            private readonly ILogger<ValidateReCaptchaTokenImpl> _logger;
            private readonly string FieldName;

            public ValidateReCaptchaTokenImpl(IReCaptchaService reCaptchaService, ILogger<ValidateReCaptchaTokenImpl> logger, string fieldName)
            {
                this._logger = logger;
                this.reCaptchaSevice = reCaptchaService;
                this.FieldName = fieldName;
            }

            public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
            {
                _logger.LogInformation("Verifying the ReCaptcha Token");
                string token = ExtractTokenFromForm(context);

                string remoteIp = context.HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty;

                if (string.IsNullOrWhiteSpace(token))
                {
                    _logger.LogInformation("while validating the ReCaptcha token found that the token was empty");
                    // fill the errors in the Model state, the action shows them on the form
                    context.ModelState.AddModelError(FieldName, "No ReCaptcha token found");

                    // A filter must either call next() or set context.Result, otherwise the user gets an empty page
                    await next();
                    return;
                }

                // Verify the token.
                ReCaptchaVerifyResponse? response;
                try
                {
                    response = await reCaptchaSevice.VerifyAsync(token, remoteIp, context.HttpContext.RequestAborted);
                }
                catch (HttpRequestException HreqEx)
                {
                    _logger.LogError(HreqEx, "While validating the Token exception occured");
                    context.Result = new StatusCodeResult(StatusCodes.Status502BadGateway);
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Exception occured when validating the ReCaptcha Token");
                    context.Result = new StatusCodeResult(StatusCodes.Status503ServiceUnavailable);
                    return;
                }

                if (response == null)
                {
                    context.ModelState.AddModelError(FieldName, "Unable to verify reCaptcha Token");
                }
                else if (!response.Success)
                {
                    context.ModelState.AddModelError(FieldName, MapCloudflareTurnstileErrorMessage(response.ErrorCodes.FirstOrDefault() ?? string.Empty));
                }
                else
                {
                    _logger.LogInformation("Captcha Token verified successfully");
                }

                await next();
            }

            private string ExtractTokenFromForm(ActionExecutingContext context)
            {
                if (context.HttpContext.Request.HasFormContentType)
                {
                    _logger.LogInformation("Extracting the Token from From");

                    if (context.HttpContext.Request.Form.TryGetValue(this.FieldName, out var token))
                    {
                        _logger.LogInformation("Token found for verifying the Captcha");
                        return token.ToString();
                    }
                    _logger.LogInformation("No Token found for the fieldName={FieldName}", this.FieldName);
                    return string.Empty;
                }
                _logger.LogInformation("ValidateReCaptchaToken works only on the form content");
                return string.Empty;
            }

            private string MapCloudflareTurnstileErrorMessage(string ErrorCode)
            {
                return ErrorCode switch
                {
                    "invalid-input-response" => "Try submitting the form again",
                    "bad-request" => "Captcha token not validated",
                    "timeout-or-duplicate" => "Try submitting the form again",
                    _ => "Error ocurred while validating the captcha token try again later"
                };
            }
        }
    }
}
