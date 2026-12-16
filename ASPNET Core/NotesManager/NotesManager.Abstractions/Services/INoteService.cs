using Microsoft.AspNetCore.Http;
using NotesManager.Domain.DTO.Note;
using NotesManager.Domain.Enums;
using NotesManager.Domain.Models;
using NotesManager.Domain.Models.Note;
using NotesManager.Domain.Response;

namespace NotesManager.Abstractions.Services
{
    /// <summary>
    /// An attachment file ready to download.
    /// </summary>
    /// <param name="FileName">Name of the file.</param>
    /// <param name="Extension">Type of the file.</param>
    /// <param name="stream">File data.</param>
    /// <param name="ContentType">MIME type of the file.</param>
    public record Attachment(string FileName, NoteAttachmentType Extension, Stream stream, string ContentType);
    public record FileAttachment(string filename, string extension, Stream stream, string ContentType);

    public interface INoteService
    {
        /// <summary>
        /// Creates a note and adds a "Created" history entry.
        /// </summary>
        /// <param name="createNote">Data of the new note.</param>
        /// <returns>The new note.</returns>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<AddNoteDTO> NewNoteAsync(CreateNote createNote, CancellationToken cancellationToken = default);
        /// <summary>
        /// Gets one page of notes using the search filters.
        /// </summary>
        /// <param name="query">Page, category, status and search text.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<PaginatedResponse<NoteDTO>> GetNotesAsync(SearchNoteQuery query, CancellationToken cancellationToken = default);
        /// <summary>
        /// Gets a note with its category, attachments and latest history.
        /// </summary>
        /// <param name="Id">Id of the note.</param>
        /// <returns>The note, or null if not found.</returns>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<NoteDTO?> GetNoteById(int Id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Exports a note as a Markdown (.md) file with its title and description.
        /// </summary>
        /// <param name="noteid">Id of the note.</param>
        /// <returns>The file ready to download, or null if the note is not found.</returns>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<Attachment?> ExportNoteToMarkdown(int noteid, CancellationToken cancellationToken = default);

        /// <summary>
        /// Exports all notes of the current user as a CSV file.
        /// </summary>
        /// <returns>The CSV file, or a failure if the user has no notes.</returns>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<ServiceResult<FileAttachment>> ExportUserNotesAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Counts notes by status. All counts are 0 when there are no notes.
        /// </summary>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<NoteStatusCountsDTO> GetNotesCountsByStatusAsync(CancellationToken cancellationToken = default);
        /// <summary>
        /// Pins or unpins a note.
        /// </summary>
        /// <param name="noteId">Id of the note.</param>
        /// <returns>Data is true if the note is now pinned.</returns>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<ServiceResult<bool>> TogglePinAsync(int noteId, CancellationToken cancellationToken = default);
        /// <summary>
        /// Replaces the title, description, status and category of a note. An empty description clears it.
        /// Adds a history entry only when something changed.
        /// </summary>
        /// <param name="updateNote">New values of the note.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The updated note, a failed result if the category can't be used, or null if the note is not found.</returns>
        public Task<ServiceResult<NoteDTO>?> UpdateAsync(UpdateNote updateNote, CancellationToken cancellationToken = default);
        /// <summary>
        /// Changes only the status of a note and adds a history entry if it changed.
        /// </summary>
        /// <param name="noteId">Id of the note.</param>
        /// <param name="status">New status.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>Data is the status of the note, or a failed result if the note is not found.</returns>
        public Task<ServiceResult<NoteStatus>> ChangeStatusAsync(int noteId, NoteStatus status, CancellationToken cancellationToken = default);
        /// <summary>
        /// Gets the pinned notes.
        /// </summary>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<List<NoteDTO>> GetPinNotesAsync(CancellationToken cancellationToken = default);
        /// <summary>
        /// Deletes a note.
        /// </summary>
        /// <param name="id">Id of the note.</param>
        /// <returns>true if deleted, false if not found.</returns>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<bool> DeleteNoteAsync(int id, CancellationToken cancellationToken = default);
        /// <summary>
        /// Gets the history of a note, newest first.
        /// </summary>
        /// <param name="noteid">Id of the note.</param>
        /// <returns>The history, or null if there is none.</returns>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<List<NoteHistoryDTO>?> GetHistoryForNoteAsync(int noteid, CancellationToken cancellationToken = default);
        /// <summary>
        /// Gets one history entry with its old and new values.
        /// </summary>
        /// <param name="id">Id of the history entry.</param>
        /// <returns>The entry, or null if not found.</returns>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<NoteDetailedHistoryDTO?> GetHistoryById(int id, CancellationToken cancellationToken = default);
        /// <summary>
        /// Brings a note back to how it was at the given history entry. The restore is added as a new history entry, so it can be undone.
        /// </summary>
        /// <param name="noteId">Id of the note.</param>
        /// <param name="historyId">Id of the history entry to restore.</param>
        /// <returns>The new history entry. It fails if not found or if nothing would change.</returns>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<ServiceResult<NoteHistoryDTO>> RestoreNoteFromHistoryAsync(int noteId, int historyId, CancellationToken cancellationToken = default);
        /// <summary>
        /// Uploads files and attaches them to a note. A note can have at most <see cref="Domain.Constants.NoteConstants.MaxNoteAttachmentCount"/> files.
        /// </summary>
        /// <param name="files">Files to upload.</param>
        /// <param name="noteId">Id of the note.</param>
        /// <returns>The added files, plus the failed ones with an error message.</returns>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<ServiceResult<List<NoteAttachmentDTO>>> AddAttachmentsToNote(List<IFormFile> files, int noteId, CancellationToken cancellationToken = default);
        /// <summary>
        /// Downloads an attachment.
        /// </summary>
        /// <param name="attachmentId">Id of the attachment.</param>
        /// <returns>The file, or null if not found.</returns>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<Attachment?> DownloadAttachmentAsync(int attachmentId, CancellationToken cancellationToken = default);
        /// <summary>
        /// Gets the file name and a temporary link to an attachment.
        /// </summary>
        /// <param name="attachmentId">Id of the attachment.</param>
        /// <returns>The name and link, or null if not found.</returns>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<(string filename, string url)?> GetFileUrlAsync(int attachmentId, CancellationToken cancellationToken = default);
        /// <summary>
        /// Deletes an attachment from file storage and the database.
        /// </summary>
        /// <param name="attachmentId">Id of the attachment.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<ServiceResult<bool>> DeleteAttachmentAsync(int attachmentId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Deletes all attachment files of a note from file storage. The database records are not deleted.
        /// </summary>
        /// <param name="noteId">Id of the note.</param>
        /// <returns>Succeeds even if some files could not be deleted; the message tells which case it was.</returns>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<ServiceResult<bool>> DeleteAttachmentsAsync(int noteId, CancellationToken cancellationToken = default);
    }
}
