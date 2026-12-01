namespace NotesManager.Services.Interfaces
{
    public interface IEmailService
    {
        public Task<bool> SendEmailAsync(string ToEmail, string Subject, string Template, Dictionary<string, string> placeHolders);
    }
}
