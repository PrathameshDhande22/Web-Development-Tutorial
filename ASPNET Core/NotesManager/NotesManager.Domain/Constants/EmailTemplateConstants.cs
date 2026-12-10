namespace NotesManager.Domain.Constants
{
    public class EmailTemplateConstants
    {
        /// <summary>Welcome email sent after a new account is created.</summary>
        public const string WelcomeEmailTemplate = "WelcomeEmail.html";

        /// <summary>Email with the link to verify a new account.</summary>
        public const string VerifyAccountTemplate = "VerifyAccount.html";

        /// <summary>Email with the link to reset the password.</summary>
        public const string ResetPasswordTemplate = "ResetPassword.html";
    }
}
