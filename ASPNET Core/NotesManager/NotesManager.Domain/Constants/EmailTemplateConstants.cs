namespace NotesManager.Domain.Constants
{
    public class EmailTemplateConstants
    {
        /// <summary>
        /// Sent once after a new account is created, introducing the app.
        /// </summary>
        public const string WelcomeEmailTemplate = "WelcomeEmail.html";

        /// <summary>
        /// Sent to confirm the email address of a newly registered account.
        /// </summary>
        public const string VerifyAccountTemplate = "VerifyAccount.html";

        /// <summary>
        /// Sent when a password reset is requested, carrying the link to choose a new password.
        /// </summary>
        public const string ResetPasswordTemplate = "ResetPassword.html";
    }
}
