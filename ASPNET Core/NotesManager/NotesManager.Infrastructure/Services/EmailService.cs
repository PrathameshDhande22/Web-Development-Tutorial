using MailKit;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using NotesManager.Abstractions.BackgroundTasks;
using NotesManager.Abstractions.Services;
using NotesManager.Domain.Configurations;
using NotesManager.Domain.Constants;
using NotesManager.Domain.Models.BackgroundTask;

namespace NotesManager.Services.Implementations
{
    public sealed class EmailService : IEmailService
    {
        private readonly EmailSettings _emailSettings;
        private readonly ILogger<EmailService> logger;
        private readonly IBackgroundTaskQueue Queue;

        // Reading the options using the IOptions interface
        public EmailService(IOptions<EmailSettings> emailSettings, ILogger<EmailService> logger, IBackgroundTaskQueue queue)
        {
            _emailSettings = emailSettings.Value;
            this.logger = logger;
            this.Queue = queue;
        }

        /// <inheritdoc/>
        public async Task<bool> SendEmailAsync(string ToEmail, string Subject, string Template, Dictionary<string, string> placeHolders)
        {
            logger.LogInformation("Sending the Email To={ToEmail}, Template={Template}", ToEmail, Template);
            try
            {
                // Prepare the Message
                MimeMessage message = new MimeMessage();

                // From Message email
                message.From.Add(new MailboxAddress(_emailSettings.FromName, _emailSettings.FromEmail));
                // To Message
                message.ReplyTo.Add(new MailboxAddress("Prathamesh Developer", "prathameshdhande534@gmail.com"));
                message.To.Add(new MailboxAddress(null, ToEmail));

                // Set the Subject
                message.Subject = Subject;

                // Read the template, replace its placeholders and send it as the Html Body
                string TemplateBody = await ReadEmailTemplate(Template);
                string HtmlBody = ApplyPlaceHolders(TemplateBody, placeHolders);

                // Send the Html Message
                message.Body = new BodyBuilder()
                {
                    HtmlBody = HtmlBody
                }.ToMessageBody();

                // Connnect the smtp client
                using var smtpClient = new SmtpClient();

                await smtpClient.ConnectAsync(_emailSettings.Server, _emailSettings.Port, false);

                if (!string.IsNullOrWhiteSpace(_emailSettings.UserName))
                {
                    await smtpClient.AuthenticateAsync(_emailSettings.UserName, _emailSettings.Password);
                }

                var res = await smtpClient.SendAsync(new SendRequest(message));

                logger.LogInformation("Sent the Email To={ToEmail} and its Response={Response}", ToEmail, res.ResponseText);

                await smtpClient.DisconnectAsync(true);
                await smtpClient.DisposeAsync();

                return true;
            }
            catch (SmtpCommandException ex)
            {
                logger.LogError(ex, "SMTP Command Exception occurred while sending email.");
                return false;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "An unexpected error occurred while sending email.");
                return false;
            }
        }

        /// <inheritdoc/>
        public async Task QueueEmailAsync(string ToEmail, string Subject, string Template, Dictionary<string, string> placeHolders)
        {
            logger.LogInformation("Queuing the Email for sending to {Email} related to {Template}", ToEmail, Template);

            EmailMessage emailMessage = new EmailMessage(ToEmail, Template, placeHolders, Subject);

            await Queue.QueueMessage(BackgroundMessage.Create(QueueMessage.Email, emailMessage));
        }

        /// <summary>
        /// Reads a template file from the EmailTemplates folder.
        /// </summary>
        /// <param name="Template">Template file name.</param>
        /// <returns>The template text.</returns>
        /// <exception cref="FileNotFoundException">When the template file does not exist.</exception>
        private async Task<string> ReadEmailTemplate(string Template)
        {
            logger.LogInformation("Reading the Template={Template} for sending the Email", Template);

            string FilePath = Path.Combine(AppContext.BaseDirectory, "EmailTemplates", Template);

            if (!File.Exists(FilePath))
            {
                logger.LogError("Incorrect Template provided because the provided file does not exist, Template={Template}, FilePath={FilePath}", Template, FilePath);
                throw new FileNotFoundException($"Email template {Template} was not found", FilePath);
            }

            return await File.ReadAllTextAsync(FilePath);
        }

        /// <summary>
        /// Replaces the {{Key}} placeholders in the template body with the values from the dictionary. Keys are matched ignoring case.
        /// </summary>
        private string ApplyPlaceHolders(string TemplateBody, Dictionary<string, string> placeHolders)
        {
            foreach (KeyValuePair<string, string> placeHolder in placeHolders)
            {
                TemplateBody = TemplateBody.Replace($"{{{{{placeHolder.Key}}}}}", placeHolder.Value, StringComparison.OrdinalIgnoreCase);
            }

            return TemplateBody;
        }
    }
}
