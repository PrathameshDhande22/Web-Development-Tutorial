using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NotesManager.Abstractions.Services;
using NotesManager.Data;
using NotesManager.Domain.Constants;
using NotesManager.Domain.DTO.Category;
using NotesManager.Domain.DTO.Note;
using NotesManager.Domain.Enums;
using NotesManager.Domain.Models;
using NotesManager.Domain.Models.Note;
using NotesManager.Domain.Response;
using NotesManager.MVC.Filters;
using System.Security.Claims;
using System.Text.Json;

namespace NotesManager.MVC.Controllers
{
    [Authorize(Roles = RoleNames.User)] // Applying the attribute completely on the controller
    public class NotesController : Controller
    {
        private NoteDbContext dbContext;
        private ILogger<NotesController> _logger;
        private ICategoryService categoryService;
        private INoteService noteService;

        // Constructor with dependency injection
        public NotesController(
            NoteDbContext dbContext,
            ILogger<NotesController> logger,
            ICategoryService categoryService,
            INoteService noteService
        )
        {
            this.dbContext = dbContext;
            this._logger = logger;
            this.categoryService = categoryService;
            this.noteService = noteService;
        }

        // This is the action method of redirect result
        public RedirectToActionResult Details(int Id)
        {
            return RedirectToAction(nameof(Index), new { Id = Id });
        }

        // Action method to get the data from the route
        [HttpGet]  // Specifying these action method as the get method only
        [Route("Notes", Name = "NotesList")]
        [Route("Note/{id:int}", Name = "NoteDetails")]
        public async Task<IActionResult> Index([FromRoute(Name = "id")] int? noteId, string? noteView, bool LoadPrevFilter = false, [FromQuery] SearchNoteQuery? searchquery = null, CancellationToken cancellationToken = default)
        {
            try
            {
                // When Id specified then show the detail view.
                if (noteId.HasValue)
                {
                    NoteDTO? note = await noteService.GetNoteById(noteId.Value, cancellationToken);
                    if (note == null)
                    {
                        // Returning the Not Found result
                        return NotFound();
                    }
                    return View("NoteDetail", note);
                }
                // Getting the cookies from the request
                string? noteViewFromCookie = string.Empty;
                if (!string.IsNullOrWhiteSpace(noteView) || !Request.Cookies.TryGetValue(NoteConstants.NotesViewCookieName, out noteViewFromCookie))
                {
                    // Setting the cookie options
                    CookieOptions options = new()
                    {
                        Expires = DateTime.UtcNow.AddDays(30),
                        IsEssential = true,
                        SameSite = SameSiteMode.Strict,
                        Secure = true
                    };

                    // Not found then Set the cookies
                    Response.Cookies.Append(NoteConstants.NotesViewCookieName, noteView ?? "Grid", options);
                }

                SearchNoteQuery searchQuery = searchquery ?? new();
                if (LoadPrevFilter)
                {
                    // Get the last notes filter using the Session
                    string? lastnotesfilter = HttpContext.Session.GetString(NoteConstants.LastNotesFilterSessionKey);
                    _logger.LogInformation("Fetched from the last applied filter {Filter}", lastnotesfilter);
                    searchQuery = !string.IsNullOrEmpty(lastnotesfilter) ? JsonSerializer.Deserialize<SearchNoteQuery>(lastnotesfilter) ?? new SearchNoteQuery() : new SearchNoteQuery();
                }

                // For getting all the notes
                List<CategoryDTO> categories = await categoryService.GetCategoriesAsync(cancellationToken);
                PaginatedResponse<NoteDTO> notes = await noteService.GetNotesAsync(searchQuery, cancellationToken);

                // NOtes View add in the ViewBag
                ViewBag.NotesView = string.IsNullOrWhiteSpace(noteViewFromCookie) ? noteView : noteViewFromCookie;

                NoteListViewModel vmmodel = new()
                {
                    Notes = notes.Data,
                    TotalNotes = notes.TotalItems,
                    Page = notes.CurrentPage,
                    TotalPage = notes.TotalPages,
                    Category = categories,
                    SearchNoteQuery = searchQuery
                };

                return View(vmmodel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occured when getting the notes");
                TempData["Error"] = "Error occured when getting the notes";
                // The view reads Model.Category, Model.Notes etc., so send an empty model instead of null
                return View(new NoteListViewModel());
            }
        }

        // defining the custom Route constraint
        [Route("note/status/{status:notestatus}")]
        [ServiceFilter<ApiExceptionFilter>]
        [HttpPut]  // put action method
        public async Task<IActionResult> Status(NoteStatus status, [FromQuery] int noteid, CancellationToken cancellationToken)
        {
            // Only the status changes here, so use the method made for it instead of a full update
            ServiceResult<NoteStatus> result = await noteService.ChangeStatusAsync(noteid, status, cancellationToken);
            if (!result.Success)
            {
                return Json(new
                {
                    message = result.Message,
                    success = false
                });
            }

            return Json(new
            {
                message = result.Message,
                success = true,
                data = result.Data
            });
        }

        [Route("note/{id:int}/history")]  // defining the route with attribute routing
        [Route("note/history/{id:int}")] // Specifying multiple route
        [HttpGet]
        public async Task<IActionResult> History(int id, CancellationToken cancellationToken)
        {
            List<NoteHistoryDTO>? history = await noteService.GetHistoryForNoteAsync(id, cancellationToken);
            if (history == null || history.Count == 0)
            {
                return NotFound();
            }
            return View(history);
        }

        // Partial View action method
        // Action method accepting the parameters from query
        [HttpPost]
        public async Task<IActionResult> MyNotes([FromQuery] SearchNoteQuery searchNote, CancellationToken cancellationToken)
        {
            try
            {
                // Setting the filter in the Session
                HttpContext.Session.SetString(NoteConstants.LastNotesFilterSessionKey, JsonSerializer.Serialize(searchNote));

                PaginatedResponse<NoteDTO> noteDTOs = await noteService.GetNotesAsync(searchNote, cancellationToken);

                // Setting the Total Counts
                ViewData["TotalNotes"] = noteDTOs.TotalItems;
                ViewData["TotalPages"] = noteDTOs.TotalPages;
                ViewData["NotesView"] = Request.Cookies.TryGetValue(NoteConstants.NotesViewCookieName, out string? noteView) ? noteView : "Grid";

                // Returning the partial view
                return PartialView(noteDTOs.Data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error Occurred when retrieving the notes for Search={Search},Status={Status},CategoryId={CategoryId}", searchNote.Search, searchNote.Search, searchNote.CategoryId);
                // Explicitly returning the status code.
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

        // Returning the File
        [HttpGet]
        public async Task<ActionResult> Export(int Id, CancellationToken cancellationToken)
        {
            Attachment? attachment = await noteService.ExportNoteToMarkdown(Id, cancellationToken);
            if (attachment == null) return NotFound();
            return File(attachment.stream, attachment.ContentType, attachment.FileName);
        }

        // Action method for using the Html Helpers
        [HttpGet]
        public async Task<IActionResult> Edit(int Id, CancellationToken cancellationToken)
        {
            NoteDTO? note = await noteService.GetNoteById(Id, cancellationToken);
            ViewBag.Categories = await categoryService.GetCategoriesAsync(cancellationToken);

            if (note == null)
            {
                // Not Found Result
                return NotFound();
            }

            UpdateNote updateNote = new()
            {
                Id = note.Id,
                CategoryId = note.CategoryId,
                Description = note.Description,
                CreatedAt = note.CreatedAt,
                Title = note.Title,
                Status = note.Status
            };

            return View(updateNote);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(UpdateNote updateNote, CancellationToken cancellationToken)
        {
            // Validate the model
            if (ModelState.IsValid)
            {
                // Update the Note
                ServiceResult<NoteDTO>? result = await noteService.UpdateAsync(updateNote, cancellationToken);
                if (result == null)
                {
                    return NotFound();
                }

                if (result.Success)
                {
                    // Success
                    TempData["Success"] = result.Message;
                    return RedirectToAction(nameof(Index), new { Id = updateNote.Id });
                }

                // The only failure is a category that can't be used, so show it under the category field
                ModelState.AddModelError(nameof(UpdateNote.CategoryId), result.Message ?? "Select a valid category");
            }

            ViewBag.Categories = await categoryService.GetCategoriesAsync(cancellationToken);
            return View(updateNote);
        }

        [HttpGet]
        public async Task<IActionResult> New(CancellationToken cancellationToken)
        {
            // Checking by Claim if user have the access to these claim
            if (User.HasClaim(ClaimNameTypes.Permission, ClaimValues.CreateNote))
            {
                try
                {
                    // Calling the service layer interface over here
                    ViewBag.Categories = await categoryService.GetCategoriesAsync(cancellationToken);

                    return View(new CreateNote());
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error Occurred");
                    return RedirectToAction("Error", "Home");
                }
            }
            return Forbid();
        }

        // Action method with post only for FromForm attribute
        [HttpPost]
        [ValidateAntiForgeryToken] // Validate the antiforgery token
        public async Task<IActionResult> New([FromForm] CreateNote createNote, CancellationToken cancellationToken)
        {
            // Checking the claim here also
            if (!User.HasClaim(ClaimNameTypes.Permission, ClaimValues.CreateNote))
            {
                // return forbid action result
                return Forbid();
            }

            int currentUserId = GetCurrentUserId();
            try
            {
                // Checking from the ModelBinding is the model state is valid or not
                if (ModelState.IsValid)
                {
                    _logger.LogInformation("Saving the Note with Title {Title}", createNote.Title);
                    createNote.UserId = currentUserId;
                    AddNoteDTO newlycreatedNote = await noteService.NewNoteAsync(createNote, cancellationToken);
                    if (newlycreatedNote != null)
                    {
                        TempData["Success"] = "Note Added";
                        return RedirectToAction(nameof(Index), new { id = newlycreatedNote.Id });
                    }
                }
                // Calling the service layer interface over here
                ViewBag.Categories = await categoryService.GetCategoriesAsync(cancellationToken);

                return View(createNote);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occured when creating the new note");
                // Setting the Tempdata as the error
                TempData["Error"] = "Error occured creating the new note";
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

        // Action method to return the JSON Data as an API Call
        [HttpPost]
        [ServiceFilter<ApiExceptionFilter>] // You cannot use the exception filter directly where the services are injected
        public async Task<IActionResult> Pin(int id, CancellationToken cancellationToken)
        {
            ServiceResult<bool> result = await noteService.TogglePinAsync(id, cancellationToken);
            if (!result.Success)
            {
                return NotFound(new
                {
                    message = result.Message
                });
            }
            return Ok(new
            {
                message = result.Message,
                success = result.Success,
                data = result.Data
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteNote(int id, CancellationToken cancellationToken)
        {
            bool deleted = await noteService.DeleteNoteAsync(id, cancellationToken);
            if (!deleted)
            {
                return NotFound();
            }
            TempData["Success"] = "Note Deleted";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [RequestSizeLimit(52428800)] // Request size attribute to apply exceed
        public async Task<IActionResult> Attachments(int id, [FromForm] UploadNoteAttachments attachments, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                // handles the 400 Bad Request Automatically
                return ValidationProblem(ModelState);
            }

            ServiceResult<List<NoteAttachmentDTO>> result = await noteService.AddAttachmentsToNote(attachments.Files, id, cancellationToken);

            if (result.Success)
            {
                List<NoteAttachmentDTO> files = result.Data ?? [];

                return Ok(new
                {
                    message = result.Message,
                    success = result.Success,
                    attachments = files.Where(f => string.IsNullOrEmpty(f.ErrorMessage)),
                    errors = files.Where(f => !string.IsNullOrEmpty(f.ErrorMessage)).Select(f => f.ErrorMessage)
                });
            }

            return BadRequest(new
            {
                message = result.Message,
                success = result.Success,
            });
        }

        public async Task<IActionResult> DownloadAttachMent(int id, CancellationToken cancellationToken)
        {
            Attachment? attachment = await noteService.DownloadAttachmentAsync(id, cancellationToken);
            if (attachment == null)
            {
                return NotFound();
            }
            return File(attachment.stream, attachment.ContentType, attachment.FileName);
        }

        [ServiceFilter<ApiExceptionFilter>]
        [HttpGet]
        public async Task<IActionResult> ViewAttachment(int id, CancellationToken cancellationToken)
        {
            var res = await noteService.GetFileUrlAsync(id, cancellationToken);
            if (!res.HasValue)
            {
                return NotFound(new
                {
                    message = "Not Attachment Found",
                    success = false
                });
            }
            return Ok(new
            {
                message = "File Url Fetched Successfully",
                success = true,
                data = new
                {
                    filename = res.Value.filename,
                    url = res.Value.url
                }
            });
        }

        [HttpPost]
        [ServiceFilter<ApiExceptionFilter>]
        public async Task<IActionResult> DeleteAttachment(int id, CancellationToken cancellationToken)
        {
            ServiceResult<bool> res = await noteService.DeleteAttachmentAsync(id, cancellationToken);
            if (!res.Success)
                return BadRequest(new
                {
                    message = res.Message,
                    success = res.Success
                });
            return Ok(new
            {
                message = res.Message,
                success = res.Success,
                data = res.Data
            });
        }

        [HttpGet] // Partial view for the History Detail
        public async Task<IActionResult> HistoryDetail(int id, int rowNumber, bool isCurrent = false, CancellationToken cancellationToken = default)
        {
            NoteDetailedHistoryDTO? historydetail = await noteService.GetHistoryById(id, cancellationToken);
            if (historydetail == null)
            {
                return NotFound();
            }
            historydetail.RowNumber = rowNumber;

            ViewData["IsCurrent"] = isCurrent;
            return PartialView(historydetail);
        }

        [HttpPost]
        [ServiceFilter<ApiExceptionFilter>]
        public async Task<IActionResult> RestoreVersion(int id, [FromQuery] int historyid, CancellationToken cancellationToken)
        {
            ServiceResult<NoteHistoryDTO> result = await noteService.RestoreNoteFromHistoryAsync(id, historyid, cancellationToken);

            // Something went wrong on the server side
            if (result.ErrorOccured)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    message = result.Message,
                    success = result.Success
                });
            }

            if (!result.Success)
            {
                return BadRequest(new
                {
                    message = result.Message,
                    success = result.Success
                });
            }

            return Ok(new
            {
                message = result.Message,
                success = result.Success,
                data = result.Data
            });
        }

        #region Private Helper Methods
        [NonAction] // This attribute indicates that this method is not an action method
        private int GetCurrentUserId()
        {
            string? useridstring = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(useridstring, out int userid))
            {
                return userid;
            }
            return 0;
        }
        #endregion

    }
}
