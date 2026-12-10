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
        private NoteDbContext dbContext;

        public NoteRepository(NoteDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        /// <summary>
        /// Get a paginated list of notes based on the provided filters.
        /// </summary>
        /// <param name="Page">Page Number must start with 1</param>
        /// <param name="CategoryId">CategoryId of the Note to Search for</param>
        /// <param name="status">Status of the Note to Search for</param>
        /// <param name="Search">Title and Content to Search</param>
        /// <returns>Returns a paginated list of notes as a <see cref="PaginatedResponse{NoteDTO}"/></returns>
        public async Task<PaginatedResponse<Note>> GetAsync(int userid, int Page = 1, int? CategoryId = null, NoteStatus? status = null, string? Search = null)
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
                PageSize = NoteConstants.PageSize,
                TotalItems = await notes.CountAsync(),
                CurrentPage = Page
            };

            // Apply pagination
            notes = notes.Skip((Page - 1) * NoteConstants.PageSize).Take(NoteConstants.PageSize);

            paginatedResponse.Data = await notes.ToListAsync();

            return paginatedResponse;
        }

        public async Task<Note> Add(CreateNote note)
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
            await dbContext.Notes.AddAsync(newnote);
            return newnote;
        }

        public Task<Note?> GetById(int userId, int id, PropertyInclude? propertyInclude = null)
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
            return query.FirstOrDefaultAsync(n => n.Id == id);
        }

        public Task<Note?> GetForUpdateAsync(int userid, int id)
        {
            return dbContext.Notes.FirstOrDefaultAsync(n => n.Id == id && n.UserId == userid);
        }

        public Task<List<Note>> GetPinnedNotes(int userId)
        {
            return dbContext.Notes
                .AsNoTracking()
                .Where(n => n.UserId == userId && n.Pinned)
                .OrderByDescending(n => n.UpdatedAt.HasValue ? n.UpdatedAt : n.CreatedAt)
                .ToListAsync();
        }

        public Task<NoteStatusCountsDTO?> GetNoteStatusCountsAsync(int userid)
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
            return query.FirstOrDefaultAsync();
        }

        public Task<int> GetNotesCountAsync(int userid)
        {
            return dbContext.Notes
                    .AsNoTracking()
                    .Where(n => n.UserId == userid)
                    .CountAsync();
        }

        public Task<int> DeleteAsync(int id)
        {
            return dbContext.Notes
                    .Include(n => n.History)
                    .Where(n => n.Id == id)
                    .ExecuteDeleteAsync();
        }

        public async Task RecordHistoryAsync(NoteHistory history)
        {
            await dbContext.NoteHistory.AddAsync(history);
        }

        public async Task<List<NoteHistoryDTO>> GetHistoryListAsync(int userId, int noteId)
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
            }).OrderByDescending(h => h.CreatedAt).ToListAsync();

            return histories;
        }

        /// <summary>
        /// Gets the latest history of the note. The row number of the latest history is the total number of histories.
        /// </summary>
        /// <param name="noteId">Id of the note</param>
        /// <returns>The latest history with the row number, or null when the note has no history</returns>
        public Task<NoteHistoryDTO?> GetLatestHistoryAsync(int noteId)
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
                .FirstOrDefaultAsync();
        }

        /// <summary>
        /// Gets all the histories of the note from the first one till the provided history, oldest first.
        /// </summary>
        /// <param name="history">History till which the histories are needed</param>
        /// <returns>List of histories ordered from oldest to newest</returns>
        public Task<List<NoteHistory>> GetHistoriesTillAsync(NoteHistory history)
        {
            return dbContext.NoteHistory
                .AsNoTracking()
                .Where(nh => nh.NoteId == history.NoteId && nh.CreatedAt <= history.CreatedAt)
                .OrderBy(nh => nh.CreatedAt)
                .ThenBy(nh => nh.Id)
                .ToListAsync();
        }

        public Task<NoteHistory?> GetDetailNoteHistory(int userId, int id)
        {
            return dbContext.NoteHistory
                .AsNoTracking()
                .Include(nh => nh.OldCategory)
                .Include(nh => nh.NewCategory)
                .SingleOrDefaultAsync(nh => nh.Id == id && nh.Note!.UserId == userId);
        }

        public void AddAttachments(NoteAttachments attachment)
        {
            dbContext.NoteAttachments.Add(attachment);
        }

        public Task<int> GetAttachmentsCountAsync(int noteid)
        {
            return dbContext.NoteAttachments
                    .AsNoTracking()
                    .Where(n => n.Noteid == noteid)
                    .CountAsync();
        }

        public Task<int> GetAttachmentsCountByUserAsync(int userid)
        {
            return dbContext.NoteAttachments
                    .AsNoTracking()
                    .Where(a => a.Note.UserId == userid)
                    .CountAsync();
        }

        public Task<NoteAttachments?> GetAttachmentByIdAsync(int userId, int id)
        {
            return dbContext.NoteAttachments.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id && a.Note.UserId == userId);
        }

        public Task<int> DeleteAttachmentAsync(int id)
        {
            return dbContext.NoteAttachments
                    .Where(a => a.Id == id)
                    .ExecuteDeleteAsync();
        }
    }
}
