using System.ComponentModel.DataAnnotations;

namespace NotesManager.Domain.Configurations
{
    public class EmailSettings
    {
        public const string Section = "Email";

        [Required]
        public string Server { get; set; } = string.Empty;

        [Required]
        [Range(1, 100000)]
        public int Port { get; set; }

        public string UserName { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string FromEmail { get; set; } = string.Empty;

        [Required]
        public string FromName { get; set; } = string.Empty;
    }
}
