using System.ComponentModel.DataAnnotations;

namespace NotesManager.Domain.Configurations
{
    public class ReCaptchaSettings
    {
        public const string Section = "ReCaptcha";

        [Required]
        public string SiteKey { get; set; } = string.Empty;

        [Required]
        public string SecretKey { get; set; } = string.Empty;
    }
}
