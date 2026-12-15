namespace NotesManager.Abstractions.Services
{
    public interface IEmailService
    {
        /// <summary>
        /// Sends an email built from an HTML template in the EmailTemplates folder.
        /// </summary>
        /// <param name="ToEmail">Who gets the email.</param>
        /// <param name="Subject">Email subject.</param>
        /// <param name="Template">Template file name. See <see cref="Domain.Constants.EmailTemplateConstants"/>.</param>
        /// <param name="placeHolders">Values that replace {{Key}} in the template.</param>
        /// <returns>true if sent.</returns>
        public Task<bool> SendEmailAsync(string ToEmail, string Subject, string Template, Dictionary<string, string> placeHolders);

        public Task QueueEmailAsync(string ToEmail, string Subject, string Template, Dictionary<string, string> placeHolders);
    }
}
