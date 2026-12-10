using Markdig;

namespace NotesManager.Services.Implementations
{
    /// <summary>Turns note markdown into HTML or plain text.</summary>
    public static class MarkdownRenderer
    {
        private static readonly System.Text.RegularExpressions.Regex DisabledTaskListCheckbox = new(
            @"(<input\b(?=[^>]*\btype\s*=\s*[\""']checkbox[\""'])(?=[^>]*\bclass\s*=\s*[\""'][^\""']*\btask-list-item-checkbox\b[^\""']*[\""'])[^>]*?)\sdisabled(?:\s*=\s*(?:[\""'][^\""']*[\""']|[^\s>]+))?",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

        /// <summary>
        /// Converts markdown to plain text.
        /// </summary>
        /// <param name="markdown">Markdown text.</param>
        /// <returns>The plain text.</returns>
        public static string ConvertToPlainText(string markdown)
        {
            return Markdown.ToPlainText(markdown);
        }

        /// <summary>
        /// Converts markdown to HTML. Task list checkboxes stay clickable.
        /// </summary>
        /// <param name="markdown">Markdown text.</param>
        /// <returns>The HTML, or the original text if converting fails.</returns>
        public static string ConvertToHTML(string markdown)
        {
            try
            {
                var pipeline = new MarkdownPipelineBuilder()
                            .UseAdvancedExtensions()
                            .UseTaskLists()
                            .UseAbbreviations()
                            .UseAlertBlocks()
                            .UseAutoLinks()
                            .UseDefinitionLists()
                            .UseMathematics()
                            .UseMediaLinks()
                            .UsePipeTables()
                            .UseEmojiAndSmiley()
                            .UseGridTables()
                            .UseFigures()
                            .Build();


                var html = Markdown.ToHtml(markdown, pipeline);

                // Markdig disables task inputs by default. Enable only its task-list
                // checkboxes so users can interact with rendered task lists.
                return DisabledTaskListCheckbox.Replace(html, "$1");
            }
            catch (Exception ex)
            {
                return markdown;
            }
        }
    }
}
