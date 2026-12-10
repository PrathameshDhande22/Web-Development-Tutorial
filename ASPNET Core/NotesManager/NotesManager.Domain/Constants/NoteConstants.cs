namespace NotesManager.Domain.Constants
{
    public static class NoteConstants
    {
        /// <summary>Number of notes shown per page.</summary>
        public const int PageSize = 9;

        /// <summary>Cookie that remembers how the notes list is shown.</summary>
        public const string NotesViewCookieName = "NotesView";

        /// <summary>Session key that remembers the last notes filter.</summary>
        public const string LastNotesFilterSessionKey = "LastNotesFilter";

        /// <summary>Number of recent notes shown on the dashboard.</summary>
        public const int RecentNoteCount = 5;

        /// <summary>Number of pinned notes to show.</summary>
        public const int PinNoteCount = 5;

        /// <summary>Most files one note can have.</summary>
        public const int MaxNoteAttachmentCount = 10;
    }
}
