using MailKit.Net.Smtp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NotesManager.Domain.Configurations;

namespace NotesManager.Services.Implementations
{
    public sealed class EmailService
    {
        private readonly EmailSettings _emailSettings;
        private readonly ILogger<EmailService> logger;

        // Reading the options using the IOptions interface
        public EmailService(IOptions<EmailSettings> emailSettings, ILogger<EmailService> logger)
        {
            _emailSettings = emailSettings.Value;
            this.logger = logger;
        }

        public async Task<bool> SendEmailAsync(string ToEmail, string Subject, string Template)
        {
            try
            {

                // Connnect the smtp client
                using var smtpClient = new SmtpClient();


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
            // Release the connection
            finally
            {

            }

            return true;
        }
    }
}
