using Microsoft.EntityFrameworkCore;
using NotesManager.Data.Models;
using NotesManager.Domain.Constants;
using NotesManager.Domain.DTO.Note;
using NotesManager.Domain.Enums;
using NotesManager.Domain.Models;
using NotesManager.Domain.Models.Note;

namespace NotesManager.Data.Repositories
{
    public class NoteRepository
    {
        private readonly NoteDbContext dbContext;

        public NoteRepository(NoteDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        /// <summary>
        /// Gets one page of the user's notes. Pinned notes come first, then the latest updated.
        /// </summary>
        /// <param name="userid">Owner of the notes.</param>
        /// <param name="Page">Page number, starting from 1.</param>
        /// <param name="CategoryId">Filter by category. Null or 0 means all.</param>
        /// <param name="status">Filter by status. Null means all.</param>
        /// <param name="Search">Text to find in the title or description.</param>
        /// <param name="PageSize">Number of notes on one page.</param>
        /// <param name="cancellationToken">Cancels the database call.</param>
        /// <returns>The page of notes with the paging details.</returns>
        public async Task<PaginatedResponse<Note>> GetAsync(int userid, int Page = 1, int? CategoryId = null, NoteStatus? status = null, string? Search = null, int PageSize = NoteConstants.PageSize, CancellationToken cancellationToken = default)
        {
            var notes = dbContext.Notes
                         .AsNoTracking()
                         .Include(n => n.Category)
                         .Where(n => n.UserId == userid)
                         .OrderByDescending(n => n.Pinned)
                         .ThenByDescending(n => n.UpdatedAt.HasValue ? n.UpdatedAt : n.CreatedAt)
                         .AsQueryable();

            // Check the Categoryid
            if (CategoryId.HasValue && CategoryId != 0)
            {
                notes = notes.Where(n => n.CategoryId == CategoryId);
            }

            // Check the status
            if (status.HasValue)
            {
                notes = notes.Where(n => n.Status == status);
            }

            // Check the Title and content
            if (!string.IsNullOrWhiteSpace(Search))
            {
                notes = notes.Where(n => n.Title.Contains(Search) || (n.Description != null && n.Description.Contains(Search)));
            }

            PaginatedResponse<Note> paginatedResponse = new()
            {
                // Report the page size that was really used, not the default
                PageSize = PageSize,
                TotalItems = await notes.CountAsync(cancellationToken),
                CurrentPage = Page
            };

            // Apply pagination
            notes = notes.Skip((Page - 1) * PageSize).Take(PageSize);

            paginatedResponse.Data = await notes.ToListAsync(cancellationToken);

            return paginatedResponse;
        }

        /// <summary>
        /// Adds a new note. It is saved when SaveChangesAsync is called.
        /// </summary>
        /// <param name="note">Data of the new note.</param>
        /// <returns>The new note.</returns>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public async Task<Note> Add(CreateNote note, CancellationToken cancellationToken = default)
        {
            Note newnote = new()
            {
                CategoryId = note.CategoryId,
                Title = note.Title,
                Status = note.Status,
                Description = note.Description,
                CreatedAt = DateTime.UtcNow,
                UserId = note.UserId
            };
            await dbContext.Notes.AddAsync(newnote, cancellationToken);
            return newnote;
        }

        /// <summary>
        /// Gets a note of the user by id. Read only, changes are not tracked.
        /// </summary>
        /// <param name="userId">Owner of the note.</param>
        /// <param name="id">Id of the note.</param>
        /// <param name="propertyInclude">Related data to load. Null loads only the note.</param>
        /// <returns>The note, or null if not found.</returns>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public Task<Note?> GetById(int userId, int id, PropertyInclude? propertyInclude = null, CancellationToken cancellationToken = default)
        {
            var query = dbContext.Notes
                        .AsNoTracking()
                        .Where(n => n.UserId == userId)
                        .AsSplitQuery();

            if (propertyInclude != null)
            {
                if (propertyInclude.IncludeCategory)
                {
                    query = query.Include(n => n.Category);
                }
                if (propertyInclude.IncludeNoteHistory)
                {
                    query = query.Include(n => n.History.OrderByDescending(h => h.CreatedAt).Take(1));
                }
                if (propertyInclude.IncludeAttachments)
                {
                    query = query.Include(n => n.Attachments.OrderByDescending(a => a.CreatedAt));
                }
            }
            return query.FirstOrDefaultAsync(n => n.Id == id, cancellationToken);
        }

        /// <summary>
        /// Gets a note of the user with tracking on, so changes to it can be saved.
        /// </summary>
        /// <param name="userid">Owner of the note.</param>
        /// <param name="id">Id of the note.</param>
        /// <returns>The note, or null if not found.</returns>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public Task<Note?> GetForUpdateAsync(int userid, int id, CancellationToken cancellationToken = default)
        {
            return dbContext.Notes.FirstOrDefaultAsync(n => n.Id == id && n.UserId == userid, cancellationToken);
        }

        /// <summary>
        /// Gets the user's pinned notes, latest updated first.
        /// </summary>
        /// <param name="userId">Owner of the notes.</param>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public Task<List<Note>> GetPinnedNotes(int userId, CancellationToken cancellationToken = default)
        {
            return dbContext.Notes
                .AsNoTracking()
                .Where(n => n.UserId == userId && n.Pinned)
                .OrderByDescending(n => n.UpdatedAt.HasValue ? n.UpdatedAt : n.CreatedAt)
                .ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Counts the user's notes by status.
        /// </summary>
        /// <param name="userid">Owner of the notes.</param>
        /// <returns>The counts, or null if the user has no notes.</returns>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public Task<NoteStatusCountsDTO?> GetNoteStatusCountsAsync(int userid, CancellationToken cancellationToken = default)
        {
            var query = from note in dbContext.Notes
                        where note.UserId == userid
                        group note by 1 into grouped
                        select new NoteStatusCountsDTO()
                        {
                            TotalCount = grouped.Count(),
                            CompletedCount = grouped.Count(n => n.Status == NoteStatus.Completed),
                            DraftCount = grouped.Count(n => n.Status == NoteStatus.Draft),
                            InProgressCount = grouped.Count(n => n.Status == NoteStatus.InProgress)
                        };
            return query.FirstOrDefaultAsync(cancellationToken);
        }

        /// <summary>
        /// Counts all notes of the user.
        /// </summary>
        /// <param name="userid">Owner of the notes.</param>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public Task<int> GetNotesCountAsync(int userid, CancellationToken cancellationToken = default)
        {
            return dbContext.Notes
                    .AsNoTracking()
                    .Where(n => n.UserId == userid)
                    .CountAsync(cancellationToken);
        }

        /// <summary>
        /// Deletes a note by id. Saves straight away. It does not check the owner, so check it before calling.
        /// </summary>
        /// <param name="id">Id of the note.</param>
        /// <returns>Number of rows deleted.</returns>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public Task<int> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            return dbContext.Notes
                    .Include(n => n.History)
                    .Where(n => n.Id == id)
                    .ExecuteDeleteAsync(cancellationToken);
        }

        /// <summary>
        /// Adds a history entry for a note. It is saved when SaveChangesAsync is called.
        /// </summary>
        /// <param name="history">The history entry to add.</param>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public async Task RecordHistoryAsync(NoteHistory history, CancellationToken cancellationToken = default)
        {
            await dbContext.NoteHistory.AddAsync(history, cancellationToken);
        }

        /// <summary>
        /// Gets the history of the user's note, newest first. RowNumber is the version number, where 1 is the first version.
        /// </summary>
        /// <param name="userId">Owner of the note.</param>
        /// <param name="noteId">Id of the note.</param>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public async Task<List<NoteHistoryDTO>> GetHistoryListAsync(int userId, int noteId, CancellationToken cancellationToken = default)
        {
            var query = dbContext.NoteHistory
               .Where(nh => nh.NoteId == noteId && nh.Note!.UserId == userId)
               .OrderBy(nh => nh.CreatedAt)
               .Select(nh => new NoteHistory()
               {
                   Id = nh.Id,
                   Action = nh.Action,
                   CreatedAt = nh.CreatedAt.DateTime,
                   NewTitle = nh.NewTitle,
               }).AsAsyncEnumerable();

            List<NoteHistoryDTO> histories = await query.Select((nh, index) => new NoteHistoryDTO
            {
                Id = nh.Id,
                ActionName = nh.Action,
                CreatedAt = nh.CreatedAt.DateTime,
                RowNumber = index + 1,
                Title = nh.NewTitle ?? string.Empty,
            }).OrderByDescending(h => h.CreatedAt).ToListAsync(cancellationToken);

            return histories;
        }

        /// <summary>
        /// Gets the latest history entry of a note. Its RowNumber is the total number of entries.
        /// </summary>
        /// <param name="noteId">Id of the note.</param>
        /// <returns>The latest entry, or null if the note has no history.</returns>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public Task<NoteHistoryDTO?> GetLatestHistoryAsync(int noteId, CancellationToken cancellationToken = default)
        {
            return dbContext.NoteHistory
                .Where(nh => nh.NoteId == noteId)
                .OrderByDescending(nh => nh.CreatedAt)
                .Select(nh => new NoteHistoryDTO()
                {
                    Id = nh.Id,
                    ActionName = nh.Action,
                    CreatedAt = nh.CreatedAt.DateTime,
                    Title = nh.NewTitle ?? string.Empty,
                    RowNumber = dbContext.NoteHistory.Count(h => h.NoteId == noteId)
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        /// <summary>
        /// Gets all history entries of the note up to and including the given one, oldest first.
        /// </summary>
        /// <param name="history">The last entry to include.</param>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public Task<List<NoteHistory>> GetHistoriesTillAsync(NoteHistory history, CancellationToken cancellationToken = default)
        {
            return dbContext.NoteHistory
                .AsNoTracking()
                .Where(nh => nh.NoteId == history.NoteId && nh.CreatedAt <= history.CreatedAt)
                .OrderBy(nh => nh.CreatedAt)
                .ThenBy(nh => nh.Id)
                .ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Gets one history entry of the user's note, with its old and new category.
        /// </summary>
        /// <param name="userId">Owner of the note.</param>
        /// <param name="id">Id of the history entry.</param>
        /// <returns>The entry, or null if not found.</returns>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public Task<NoteHistory?> GetDetailNoteHistory(int userId, int id, CancellationToken cancellationToken = default)
        {
            return dbContext.NoteHistory
                .AsNoTracking()
                .Include(nh => nh.OldCategory)
                .Include(nh => nh.NewCategory)
                .SingleOrDefaultAsync(nh => nh.Id == id && nh.Note!.UserId == userId, cancellationToken);
        }

        /// <summary>
        /// Adds an attachment record. It is saved when SaveChangesAsync is called.
        /// </summary>
        /// <param name="attachment">The attachment to add.</param>
        public void AddAttachments(NoteAttachments attachment)
        {
            dbContext.NoteAttachments.Add(attachment);
        }

        /// <summary>
        /// Counts the attachments of a note.
        /// </summary>
        /// <param name="noteid">Id of the note.</param>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public Task<int> GetAttachmentsCountAsync(int noteid, CancellationToken cancellationToken = default)
        {
            return dbContext.NoteAttachments
                    .AsNoTracking()
                    .Where(n => n.Noteid == noteid)
                    .CountAsync(cancellationToken);
        }

        /// <summary>
        /// Counts the attachments across all of the user's notes.
        /// </summary>
        /// <param name="userid">Owner of the notes.</param>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public Task<int> GetAttachmentsCountByUserAsync(int userid, CancellationToken cancellationToken = default)
        {
            return dbContext.NoteAttachments
                    .AsNoTracking()
                    .Where(a => a.Note.UserId == userid)
                    .CountAsync(cancellationToken);
        }

        /// <summary>
        /// Gets an attachment by id, only if it belongs to the user's note.
        /// </summary>
        /// <param name="userId">Owner of the note.</param>
        /// <param name="id">Id of the attachment.</param>
        /// <returns>The attachment, or null if not found.</returns>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public Task<NoteAttachments?> GetAttachmentByIdAsync(int userId, int id, CancellationToken cancellationToken = default)
        {
            return dbContext.NoteAttachments.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id && a.Note.UserId == userId, cancellationToken);
        }

        /// <summary>
        /// Deletes an attachment record by id. Saves straight away. The file in storage is not deleted.
        /// </summary>
        /// <param name="id">Id of the attachment.</param>
        /// <returns>Number of rows deleted.</returns>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public Task<int> DeleteAttachmentAsync(int id, CancellationToken cancellationToken = default)
        {
            return dbContext.NoteAttachments
                    .Where(a => a.Id == id)
                    .ExecuteDeleteAsync(cancellationToken);
        }

        /// <summary>
        /// Gets all attachments of the user's note.
        /// </summary>
        /// <param name="userId">Owner of the note.</param>
        /// <param name="noteId">Id of the note.</param>
        /// <returns>The attachments, or an empty list if there are none.</returns>
        /// <param name="cancellationToken">Cancels the database call.</param>
        public Task<List<NoteAttachments>> GetAttachmentsAsync(int userId, int noteId, CancellationToken cancellationToken = default)
        {
            return dbContext.NoteAttachments
                   .AsNoTracking()
                   .Where(nh => nh.Noteid == noteId && nh.Note.UserId == userId)
                   .ToListAsync(cancellationToken);
        }
    }
}
