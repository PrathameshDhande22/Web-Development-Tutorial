using CsvHelper;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using NotesManager.Abstractions.Services;
using NotesManager.Data.Interfaces;
using NotesManager.Data.Models;
using NotesManager.Data.Repositories;
using NotesManager.Domain.Constants;
using NotesManager.Domain.DTO.Note;
using NotesManager.Domain.Enums;
using NotesManager.Domain.Models;
using NotesManager.Domain.Models.Note;
using NotesManager.Domain.Response;
using NotesManager.Services.Mappings;
using System.Net.Mime;

namespace NotesManager.Services.Implementations
{
    public class NoteService : INoteService
    {
        private readonly NoteRepository noteRepository;
        private readonly ILogger<NoteService> logger;
        // Injecting the unit of work for saving the entities in one save only
        private readonly IUnitOfWork unitOfWork;
        private readonly IBlobService fileUploadService;
        private readonly ICurrentUserService currentUserService;

        public NoteService(NoteRepository noteRepository, ILogger<NoteService> logger, IUnitOfWork unitofwork, IBlobService fileUploadService, ICurrentUserService currentUserService)
        {
            this.noteRepository = noteRepository;
            this.logger = logger;
            this.currentUserService = currentUserService;
            this.unitOfWork = unitofwork;
            this.fileUploadService = fileUploadService;
        }

        #region Notes
        /// <inheritdoc/>
        public async Task<NoteDTO?> GetNoteById(int Id, CancellationToken cancellationToken = default)
        {
            try
            {
                Note? note = await noteRepository.GetById(currentUserService.UserId, Id, new Data.PropertyInclude { IncludeAttachments = true, IncludeCategory = true }, cancellationToken);
                if (note == null)
                {
                    return null;
                }

                // Latest history with the correct version number
                NoteHistoryDTO? currentHistory = await noteRepository.GetLatestHistoryAsync(Id, cancellationToken);

                NoteDTO noteDTO = note.ToDto();
                noteDTO.CurrentHistory = currentHistory;
                return noteDTO;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occured when fetching the note for Id={Id}", Id);
                throw;
            }
        }

        /// <inheritdoc/>
        public async Task<PaginatedResponse<NoteDTO>> GetNotesAsync(SearchNoteQuery searchQuery, CancellationToken cancellationToken = default)
        {
            try
            {
                if (searchQuery.Page <= 0)
                {
                    searchQuery.Page = 1;
                }

                PaginatedResponse<Note> notes = await noteRepository.GetAsync(currentUserService.UserId, searchQuery.Page, searchQuery?.CategoryId, searchQuery?.Status, searchQuery?.Search, cancellationToken: cancellationToken);

                return new PaginatedResponse<NoteDTO>()
                {
                    CurrentPage = notes.CurrentPage,
                    PageSize = notes.PageSize,
                    TotalItems = notes.TotalItems,
                    Data = notes.Data.Select(n => n.ToDto()).ToList()
                };
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occured when getting the notes");
                throw;
            }
        }

        /// <inheritdoc/>
        public async Task<AddNoteDTO> NewNoteAsync(CreateNote createNote, CancellationToken cancellationToken = default)
        {
            try
            {
                // Add Note
                Note note = await noteRepository.Add(createNote, cancellationToken);

                // Record the Creation History
                NoteHistory history = new()
                {
                    Action = "Created",
                    NewCategoryId = note.CategoryId,
                    NewDescripton = note.Description,
                    NewStatus = note.Status,
                    NewTitle = note.Title,
                    Note = note
                };

                await noteRepository.RecordHistoryAsync(history, cancellationToken);

                // use the unit of work to save
                await unitOfWork.SaveChangesAsync(cancellationToken);

                return new AddNoteDTO()
                {
                    Id = note.Id,
                    CategoryId = note.CategoryId,
                    Description = note.Description,
                    Status = note.Status,
                    Title = note.Title
                };
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occured when creating the new note");
                // Throw directly to maintain the stack of the exception
                throw;
            }
        }

        /// <inheritdoc/>
        public async Task<NoteStatusCountsDTO> GetNotesCountsByStatusAsync(CancellationToken cancellationToken = default)
        {
            return await noteRepository.GetNoteStatusCountsAsync(currentUserService.UserId, cancellationToken) ?? new NoteStatusCountsDTO()
            {
                CompletedCount = 0,
                DraftCount = 0,
                InProgressCount = 0,
                TotalCount = 0
            };
        }

        /// <inheritdoc/>
        public async Task<ServiceResult<bool>> TogglePinAsync(int noteid, CancellationToken cancellationToken = default)
        {
            Note? note = await noteRepository.GetForUpdateAsync(currentUserService.UserId, noteid, cancellationToken);
            if (note == null)
            {
                logger.LogError("Tried to get notes with id={Id} which does not exists", noteid);
                return ServiceResult<bool>.Fail("Note with id not found");
            }

            note.Pinned = !note.Pinned;
            await unitOfWork.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Pinned the Note with id={Id} Pin={Pin}", noteid, note.Pinned);
            return ServiceResult<bool>.Ok(note.Pinned, note.Pinned ? "note pin successfully" : "note unpin successfully");
        }

        /// <inheritdoc/>
        public async Task<NoteDTO?> UpdateAsync(UpdateNote updateNote, CancellationToken cancellationToken = default)
        {
            Note? note = await noteRepository.GetForUpdateAsync(currentUserService.UserId, updateNote.Id, cancellationToken);
            if (note == null)
            {
                logger.LogError("Note with id={Id} does not exists", updateNote.Id);
                return null;
            }

            // Store old values for history
            string? oldTitle = note.Title;
            string? oldDescription = note.Description;
            NoteStatus? oldStatus = note.Status;
            int? oldCategoryId = note.CategoryId;

            // Apply updates
            note.Title = string.IsNullOrWhiteSpace(updateNote.Title) ? note.Title : updateNote.Title;
            note.UpdatedAt = DateTime.UtcNow;
            note.Description = string.IsNullOrWhiteSpace(updateNote.Description) ? note.Description : updateNote.Description;
            note.Status = updateNote.Status == note.Status ? note.Status : updateNote.Status;
            note.CategoryId = updateNote.CategoryId == 0 || updateNote.CategoryId == note.CategoryId ? note.CategoryId : updateNote.CategoryId;

            // Check what changed
            bool titleChanged = note.Title != oldTitle;
            bool descriptionChanged = note.Description != oldDescription;
            bool statusChanged = note.Status != oldStatus;
            bool categoryChanged = note.CategoryId != oldCategoryId;

            // Determine action
            string action = GetUpdateAction(titleChanged, descriptionChanged, statusChanged, categoryChanged, note.Status);

            // Record the Update
            NoteHistory newhistory = new()
            {
                NoteId = note.Id,
                Action = action,
                OldTitle = titleChanged ? oldTitle : null,
                NewTitle = note.Title,
                OldDescription = descriptionChanged ? oldDescription : null,
                NewDescripton = descriptionChanged ? note.Description : null,
                OldStatus = statusChanged ? oldStatus : null,
                NewStatus = statusChanged ? note.Status : null,
                OldCategoryId = categoryChanged ? oldCategoryId : null,
                NewCategoryId = categoryChanged ? note.CategoryId : null,
                Note = note
            };

            await noteRepository.RecordHistoryAsync(newhistory, cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return note.ToDto();
        }

        /// <inheritdoc/>
        public async Task<ServiceResult<NoteStatus>> ChangeStatusAsync(int noteId, NoteStatus status, CancellationToken cancellationToken = default)
        {
            Note? note = await noteRepository.GetForUpdateAsync(currentUserService.UserId, noteId, cancellationToken);
            if (note == null)
            {
                logger.LogError("Note with id={Id} does not exists", noteId);
                return ServiceResult<NoteStatus>.Fail("Note with provided id does'nt exist");
            }

            if (note.Status == status)
            {
                return ServiceResult<NoteStatus>.Ok(status, "Note status updated");
            }

            NoteHistory history = new()
            {
                NoteId = note.Id,
                Action = GetUpdateAction(false, false, true, false, status),
                NewTitle = note.Title,
                OldStatus = note.Status,
                NewStatus = status,
                Note = note
            };

            note.Status = status;
            note.UpdatedAt = DateTime.UtcNow;

            await noteRepository.RecordHistoryAsync(history, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Changed the status of the Note with id={Id} to {Status}", note.Id, status);
            return ServiceResult<NoteStatus>.Ok(status, "Note status updated");
        }

        /// <inheritdoc/>
        public async Task<List<NoteDTO>> GetPinNotesAsync(CancellationToken cancellationToken = default)
        {
            List<Note> pinnotes = await noteRepository.GetPinnedNotes(currentUserService.UserId, cancellationToken);
            return pinnotes.Select(n => n.ToDto()).ToList();
        }

        /// <inheritdoc/>
        public async Task<bool> DeleteNoteAsync(int id, CancellationToken cancellationToken = default)
        {
            Note? note = await noteRepository.GetById(currentUserService.UserId, id, cancellationToken: cancellationToken);
            if (note == null)
            {
                return false;
            }

            // Before deleting delete from the attachments
            logger.LogInformation("Deleting all the attachments related to NoteId={NoteId} for Userid={UserId}", note.Id, currentUserService.UserId);
            await DeleteAttachmentsAsync(note.Id, cancellationToken);

            int noofrow = await noteRepository.DeleteAsync(id, cancellationToken);
            logger.LogInformation("Deleted a Note with Id={Id} which affected Rows={Rows}", id, noofrow);
            return noofrow > 0;
        }

        /// <inheritdoc/>
        public async Task<Attachment?> ExportNoteToMarkdown(int noteid, CancellationToken cancellationToken = default)
        {
            Note? note = await noteRepository.GetById(currentUserService.UserId, noteid, cancellationToken: cancellationToken);
            if (note == null)
            {
                logger.LogInformation("Note with Id={NoteId} not found for Userid={userid}", noteid, currentUserService.UserId);
                return null;
            }

            string content = $"""
                # {note.Title}

                {note.Description}
                """;

            var memoryStream = new MemoryStream();
            using var streamWriter = new StreamWriter(memoryStream, leaveOpen: true);
            streamWriter.Write(content);
            streamWriter.Flush();

            memoryStream.Position = 0;

            return new Attachment($"{note.Title.ToLower()}.md", NoteAttachmentType.MD, memoryStream, MediaTypeNames.Text.Markdown);
        }
        #endregion

        #region NoteHistory
        /// <inheritdoc/>
        public async Task<List<NoteHistoryDTO>?> GetHistoryForNoteAsync(int noteid, CancellationToken cancellationToken = default)
        {
            List<NoteHistoryDTO> history = await noteRepository.GetHistoryListAsync(currentUserService.UserId, noteid, cancellationToken);
            if (history.Count == 0)
            {
                logger.LogInformation("No history found for Note with Id={Id}", noteid);
                return null;
            }
            return history;
        }

        /// <inheritdoc/>
        public async Task<NoteDetailedHistoryDTO?> GetHistoryById(int id, CancellationToken cancellationToken = default)
        {
            NoteHistory? history = await noteRepository.GetDetailNoteHistory(currentUserService.UserId, id, cancellationToken);
            if (history == null)
            {
                logger.LogInformation("No history found for NoteHistory with Id={Id}", id);
                return null;
            }

            return new NoteDetailedHistoryDTO()
            {
                Id = history.Id,
                ActionName = history.Action,
                CreatedAt = history.CreatedAt.DateTime,
                NewCategoryId = history.NewCategoryId,
                NewDescripton = history.NewDescripton,
                NewStatus = history.NewStatus,
                NewTitle = history.NewTitle,
                OldCategoryId = history.OldCategoryId,
                OldDescription = history.OldDescription,
                OldStatus = history.OldStatus,
                OldTitle = history.OldTitle,
                OldCategoryName = history.OldCategory?.Name,
                NewCategoryName = history.NewCategory?.Name
            };
        }

        /// <inheritdoc/>
        public async Task<ServiceResult<NoteHistoryDTO>> RestoreNoteFromHistoryAsync(int noteId, int historyId, CancellationToken cancellationToken = default)
        {
            NoteHistory? noteHistory = await noteRepository.GetDetailNoteHistory(currentUserService.UserId, historyId, cancellationToken);
            if (noteHistory == null || noteHistory.NoteId != noteId)
            {
                logger.LogError("Tried restoring the history to Note for the NoteId={NoteId} HistoryId={Id}", noteId, historyId);
                return ServiceResult<NoteHistoryDTO>.Fail("History not found");
            }

            Note? note = await noteRepository.GetForUpdateAsync(currentUserService.UserId, noteHistory.NoteId, cancellationToken);
            if (note == null)
            {
                logger.LogError("Note not found for Noteid={Id} while restoring the history but found the NoteHistory with HistoryId={NoteHistoryId}", noteHistory.NoteId, noteHistory.Id);
                return ServiceResult<NoteHistoryDTO>.Error("Note for provided history id not found");
            }

            logger.LogInformation("Restoring the note NoteId={NoteId} with History={HistoryId}", noteHistory.NoteId, noteHistory.Id);

            // History stores only the changed fields, so the latest value of each field till these version is the note at that version
            List<NoteHistory> histories = await noteRepository.GetHistoriesTillAsync(noteHistory, cancellationToken);
            string version = $"v{histories.Count}";

            string restoredTitle = histories.Last(h => h.NewTitle != null).NewTitle!;
            string? restoredDescription = histories.LastOrDefault(h => h.NewDescripton != null)?.NewDescripton;
            NoteStatus restoredStatus = histories.Last(h => h.NewStatus != null).NewStatus!.Value;
            int restoredCategoryId = histories.Last(h => h.NewCategoryId != null).NewCategoryId!.Value;

            // Check what will change
            bool titleChanged = note.Title != restoredTitle;
            bool descriptionChanged = note.Description != restoredDescription;
            bool statusChanged = note.Status != restoredStatus;
            bool categoryChanged = note.CategoryId != restoredCategoryId;

            if (!titleChanged && !descriptionChanged && !statusChanged && !categoryChanged)
            {
                return ServiceResult<NoteHistoryDTO>.Fail($"Note is already same as {version}");
            }

            // Record the restore as a new history so it can also be undone
            NoteHistory restoreHistory = new()
            {
                NoteId = note.Id,
                Action = $"Restored {version}",
                OldTitle = titleChanged ? note.Title : null,
                NewTitle = restoredTitle,
                OldDescription = descriptionChanged ? note.Description : null,
                NewDescripton = descriptionChanged ? restoredDescription : null,
                OldStatus = statusChanged ? note.Status : null,
                NewStatus = statusChanged ? restoredStatus : null,
                OldCategoryId = categoryChanged ? note.CategoryId : null,
                NewCategoryId = categoryChanged ? restoredCategoryId : null,
                Note = note
            };

            // Restore the note
            note.Title = restoredTitle;
            note.Description = restoredDescription;
            note.Status = restoredStatus;
            note.CategoryId = restoredCategoryId;
            note.UpdatedAt = DateTime.UtcNow;

            await noteRepository.RecordHistoryAsync(restoreHistory, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Restored the note NoteId={NoteId} to {Version}", note.Id, version);

            return ServiceResult<NoteHistoryDTO>.Ok(new NoteHistoryDTO()
            {
                Id = restoreHistory.Id,
                ActionName = restoreHistory.Action,
                CreatedAt = restoreHistory.CreatedAt.DateTime,
                Title = note.Title
            }, $"Note restored to {version}");
        }
        #endregion

        #region Attachments
        /// <inheritdoc/>
        public async Task<ServiceResult<List<NoteAttachmentDTO>>> AddAttachmentsToNote(List<IFormFile> files, int noteId, CancellationToken cancellationToken = default)
        {
            Note? note = await noteRepository.GetById(currentUserService.UserId, noteId, cancellationToken: cancellationToken);
            if (note == null)
            {
                return ServiceResult<List<NoteAttachmentDTO>>.Fail("Note with these id does not exists");
            }

            // Max attachment Validation
            int attachmentCounts = await noteRepository.GetAttachmentsCountAsync(noteId, cancellationToken);
            int remainingAttachment = NoteConstants.MaxNoteAttachmentCount - attachmentCounts;
            if (files.Count > remainingAttachment)
            {
                return ServiceResult<List<NoteAttachmentDTO>>.Fail(remainingAttachment <= 0 ? $"a note can have only {NoteConstants.MaxNoteAttachmentCount} attachments" : $"Only {remainingAttachment} more files(s) can be attached to this note");
            }

            // Upload all the files to S3 concurrently and wait for all of them to complete
            var uploads = await Task.WhenAll(files.Select(async file =>
            {
                string filePath = $"{noteId}/{Guid.NewGuid()}_{file.FileName}";
                bool uploaded = await fileUploadService.UploadAsync(file, filePath, file.ContentType, cancellationToken);
                return (File: file, FilePath: filePath, Uploaded: uploaded);
            }));

            List<NoteAttachments> addedAttachments = uploads
                .Where(u => u.Uploaded)
                .Select(u => new NoteAttachments()
                {
                    Extension = GetNoteAttachmentType(u.File.ContentType),
                    FilePath = u.FilePath,
                    Length = u.File.Length,
                    Name = u.File.FileName,
                    Noteid = note.Id
                })
                .ToList();

            List<NoteAttachmentDTO> failedAttachments = uploads
                .Where(u => !u.Uploaded)
                .Select(u => new NoteAttachmentDTO()
                {
                    FileName = u.File.FileName,
                    Size = u.File.Length,
                    ErrorMessage = $"{u.File.FileName} failed to upload. Try again with this file later"
                })
                .ToList();

            if (addedAttachments.Count == 0)
            {
                logger.LogInformation("All the attachments failed to upload for NoteId={Id}", noteId);
                return ServiceResult<List<NoteAttachmentDTO>>.Fail("Files failed to upload. No attachments added");
            }

            addedAttachments.ForEach(noteRepository.AddAttachments);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            List<NoteAttachmentDTO> result = addedAttachments
                .Select(a => a.ToDto())
                .Concat(failedAttachments)
                .ToList();

            if (failedAttachments.Count > 0)
            {
                logger.LogInformation("{Count} attachments failed to upload for NoteId={Id}", failedAttachments.Count, noteId);
                return ServiceResult<List<NoteAttachmentDTO>>.Ok(result, "Some files failed to upload");
            }
            return ServiceResult<List<NoteAttachmentDTO>>.Ok(result, "Files attached successfully");
        }

        /// <inheritdoc/>
        public async Task<(string filename, string url)?> GetFileUrlAsync(int attachmentId, CancellationToken cancellationToken = default)
        {
            NoteAttachments? attachment = await noteRepository.GetAttachmentByIdAsync(currentUserService.UserId, attachmentId, cancellationToken);
            if (attachment == null)
            {
                return null;
            }
            string url = await fileUploadService.GetFileUrlAsync(attachment.FilePath);
            return (attachment.Name, url);
        }

        /// <inheritdoc/>
        public async Task<Attachment?> DownloadAttachmentAsync(int attachmentId, CancellationToken cancellationToken = default)
        {
            NoteAttachments? attachments = await noteRepository.GetAttachmentByIdAsync(currentUserService.UserId, attachmentId, cancellationToken);
            if (attachments == null)
            {
                logger.LogInformation("No Attachments found for Attachment Id={Id}", attachmentId);
                return null;
            }
            Stream? attachmentStream = await fileUploadService.DownloadFileAsync(attachments.FilePath, cancellationToken);
            if (attachmentStream == null)
            {
                logger.LogInformation("No Stream file found for the Attachments Attachment={Id} NoteId={Id}", attachments.Id, attachments.Noteid);
                return null;
            }
            return new Attachment(attachments.Name, attachments.Extension, attachmentStream, GetContentTypeFromAttachmentType(attachments.Extension));
        }

        /// <inheritdoc/>
        public async Task<ServiceResult<bool>> DeleteAttachmentAsync(int attachmentId, CancellationToken cancellationToken = default)
        {
            NoteAttachments? attachments = await noteRepository.GetAttachmentByIdAsync(currentUserService.UserId, attachmentId, cancellationToken);
            if (attachments == null)
            {
                logger.LogError("No Attachments found for Attachment Id={Id}", attachmentId);
                return ServiceResult<bool>.Fail("No Attachments found");
            }

            logger.LogInformation("Deleting the Attachments for Note Id={Id}, Attachment Name={Name}", attachments.Noteid, attachments.Name);

            // Delete from the blob
            bool isDeletedResponse = await fileUploadService.DeleteAsync(attachments.FilePath, cancellationToken);
            if (!isDeletedResponse)
            {
                return ServiceResult<bool>.Fail("Failed to delete the File");
            }

            // Delete from the Db.
            int deletedCount = await noteRepository.DeleteAttachmentAsync(attachmentId, cancellationToken);
            if (deletedCount > 0)
            {
                logger.LogInformation("Deleted the Attachment for Id={Id} Affected rows in Delete {rowCount}", attachmentId, deletedCount);
                return ServiceResult<bool>.Ok(true, "Attachment deleted successfully");
            }
            return ServiceResult<bool>.Fail("Failed to delete the attachment");
        }

        /// <inheritdoc/>
        public async Task<ServiceResult<bool>> DeleteAttachmentsAsync(int noteId, CancellationToken cancellationToken = default)
        {
            // Get all the attachments which are related to notes
            List<NoteAttachments> attachments = await noteRepository.GetAttachmentsAsync(currentUserService.UserId, noteId, cancellationToken);
            if (attachments.Count == 0)
            {
                logger.LogInformation("No attachments found for NoteId={Noteid}", noteId);
                return ServiceResult<bool>.Ok(true, "There was no attachments");
            }

            bool[] tasks = await Task.WhenAll(attachments.Select(files => fileUploadService.DeleteAsync(files.FilePath, cancellationToken)));

            if (tasks.Length == 0)
            {
                logger.LogWarning("Something weird happened when deleting the blob investigate for the attachments of NoteId={NoteId}", noteId);
                return ServiceResult<bool>.Fail("Error Occured deleting the attachments");
            }
            return tasks.All(t => t == true) ? ServiceResult<bool>.Ok(true, "All blobs deleted successfully") : ServiceResult<bool>.Ok(true, "Some blobs not able to delete");
        }
        #endregion

        #region Exports 
        /// <inheritdoc/>
        public async Task<ServiceResult<FileAttachment>> ExportUserNotesAsync(CancellationToken cancellationToken = default)
        {
            // Get all the notes which belongs to the user
            PaginatedResponse<Note> response = await noteRepository.GetAsync(currentUserService.UserId, 1, PageSize: int.MaxValue, cancellationToken: cancellationToken);

            if (response.TotalItems == 0)
            {
                logger.LogInformation("There are no notes which are need to be exported skipping the export for UserId={Userid}", currentUserService.UserId);
                return ServiceResult<FileAttachment>.Fail("There are no Notes present for these user");
            }

            MemoryStream stream = new MemoryStream();
            using var csvWriter = CsvWriter.Create(stream, leaveOpen: true);

            csvWriter.WriteHeader("Id", "Title", "Description", "Category", "Status", "CreatedAt", "Pinned");

            foreach (Note note in response.Data)
            {
                csvWriter.WriteField(note.Id);
                csvWriter.WriteField(note.Title);
                csvWriter.WriteField(note.Description);
                csvWriter.WriteField(note.Category.Name);
                csvWriter.WriteField(Enum.GetName<NoteStatus>(note.Status));
                csvWriter.WriteField(note.CreatedAt);
                csvWriter.WriteField(note.Pinned);
                csvWriter.EndRecord();
            }

            return ServiceResult<FileAttachment>.Ok(new FileAttachment("notes.csv", ".csv", stream, MediaTypeNames.Text.Csv), "File generated successfully");
        }

        #endregion

        #region Helper Methods
        /// <summary>
        /// Picks the history action name: "Status -> X" when only the status changed, otherwise "Edited".
        /// </summary>
        private string GetUpdateAction(bool titleChanged, bool descriptionChanged, bool statusChanged, bool categoryChanged, NoteStatus newStatus)
        {
            if (!titleChanged && !descriptionChanged && !categoryChanged && statusChanged)
                return $"Status -> {newStatus}";
            return "Edited";
        }

        /// <summary>
        /// Maps a MIME type to an attachment type. Unknown types become PNG.
        /// </summary>
        /// <param name="Extension">MIME type of the file.</param>
        private NoteAttachmentType GetNoteAttachmentType(string Extension)
        {
            return Extension switch
            {
                "image/png" => NoteAttachmentType.PNG,
                "image/jpg" or "image/jpeg" => NoteAttachmentType.JPG,
                "application/pdf" => NoteAttachmentType.PDF,
                _ => NoteAttachmentType.PNG,
            };
        }

        /// <summary>
        /// Maps an attachment type to its MIME type.
        /// </summary>
        /// <param name="attachmentType">Type of the attachment.</param>
        private string GetContentTypeFromAttachmentType(NoteAttachmentType attachmentType)
        {
            return attachmentType switch
            {
                NoteAttachmentType.PDF => "application/pdf",
                NoteAttachmentType.JPG => "image/jpg",
                NoteAttachmentType.PNG => "image/png",
                _ => "image/jpeg"
            };

        }
        #endregion

    }
}
