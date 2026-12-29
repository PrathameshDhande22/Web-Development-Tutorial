namespace NotesManager.Domain.Enums
{
    public enum ServiceStatus : int
    {
        Success = 1,
        Error = 2,
        Conflict = 3,
        NotFound = 4,
        ValidationError = 5,
        Exception = 6
    }
}
