namespace NotesManager.Data
{
    public class PropertyInclude
    {
        /// <summary>Load the note's category.</summary>
        public bool IncludeCategory { get; set; }
        /// <summary>Load the note's latest history entry.</summary>
        public bool IncludeNoteHistory { get; set; }
        /// <summary>Load the note's attachments, newest first.</summary>
        public bool IncludeAttachments { get; set; }
    }
}
