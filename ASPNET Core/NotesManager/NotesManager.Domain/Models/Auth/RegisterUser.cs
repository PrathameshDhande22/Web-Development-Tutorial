namespace NotesManager.Domain.Models.Auth
{
    public class RegisterUser : UserRegisteredResponse
    {
        public string Password { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
