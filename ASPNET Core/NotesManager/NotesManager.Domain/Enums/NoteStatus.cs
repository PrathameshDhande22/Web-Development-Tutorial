namespace NotesManager.Domain.Enums
{
    public enum NoteStatus : int
    {
        /// <summary>Not started yet.</summary>
        Draft = 1,
        /// <summary>Being worked on.</summary>
        InProgress = 2,
        /// <summary>Done.</summary>
        Completed = 3
    }
}
