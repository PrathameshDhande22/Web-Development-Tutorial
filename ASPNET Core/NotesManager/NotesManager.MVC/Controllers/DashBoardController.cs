using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NotesManager.Abstractions.Services;
using NotesManager.Domain.Constants;
using NotesManager.Domain.DTO.Note;
using NotesManager.Domain.Models.Note;

namespace NotesManager.MVC.Controllers
{
    public class DashBoardController : Controller
    {
        private readonly INoteService noteService;
        private readonly ILogger<DashBoardController> logger;

        public DashBoardController(INoteService noteService, ILogger<DashBoardController> logger)
        {
            this.noteService = noteService;
            this.logger = logger;
        }

        [Authorize(Roles = RoleNames.User)]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            // Get Recently updated notes
            List<NoteDTO> recentnotes = (await noteService.GetNotesAsync(new SearchNoteQuery(), cancellationToken)).Data.Take(NoteConstants.RecentNoteCount).ToList();

            return View(recentnotes);
        }
    }
}
