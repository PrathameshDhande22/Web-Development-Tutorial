using System.ComponentModel.DataAnnotations;

namespace NotesManager.Domain.Configurations
{
    public class JwtSettings
    {
        public const string Section = "Jwt";

        [Required]
        public string Secret { get; set; } = string.Empty;

        [Required]
        public string Audience { get; set; } = string.Empty;

        [Required]
        public string Issuer { get; set; } = string.Empty;

        [Required]
        [Range(int.MinValue, int.MaxValue)]
        public int Expiry { get; set; }

        [Required]
        [Range(int.MinValue, int.MaxValue)]
        public int RefreshExpiryDays { get; set; }
    }
}
