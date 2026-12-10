using NotesManager.Domain.Enums;

namespace NotesManager.Domain.Constants
{
    public static class CategoryConstants
    {
        /// <summary>Label and badge color for each note status.</summary>
        public static readonly Dictionary<NoteStatus, (string label, string color)> StatusMapping = new()
        {
            {NoteStatus.Draft,("Draft","bg-gray-400")},
            {NoteStatus.InProgress,("In progress","bg-orange-500") },
            {NoteStatus.Completed,("Completed","bg-green-400") }
        };

        /// <summary>Colors that can be picked for a category.</summary>
        public static readonly List<string> Colors = [
            "gray",
            "amber",
            "orange",
            "yellow",
            "green",
            "blue",
            "purple",
            "pink",
            "red"
        ];
    }
}
