namespace NotesManager.Domain.Models.BackgroundTask
{
    public sealed record EmailMessage(string Email, string Template, Dictionary<string, string> PlaceHolders, string Subject);
}
