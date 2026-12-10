namespace NotesManager.Services.Interfaces
{
    public interface ICurrentUserService
    {
        /// <summary>Id of the signed-in user, or 0 if no one is signed in.</summary>
        public int UserId { get; }
    }
}
