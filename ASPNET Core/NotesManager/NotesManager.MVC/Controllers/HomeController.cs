using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NotesManager.Abstractions.BackgroundTasks;
using NotesManager.Abstractions.Services;
using NotesManager.Domain.Constants;
using NotesManager.Domain.StaticData;
using System.Net.Mime;

namespace NotesManager.MVC.Controllers
{
    // Settings the Response cache
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [AllowAnonymous]
    public class HomeController : Controller
    {
        private readonly IEmailService emailService;
        private readonly IBackgroundTaskQueue taskQueue;

        public HomeController(IEmailService emailservice,IBackgroundTaskQueue queue)
        {
            this.emailService = emailservice;
            this.taskQueue = queue;
        }

        // You can even declare the property with attribute ViewData
        [ViewData]
        public string About { get; set; } = string.Empty;

        // Returning the View result
        public ActionResult Index()
        {
            // Checking here only if the user is authenticated or not
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                if (User.IsInRole(RoleNames.Admin))
                {
                    return RedirectToAction("Index", "Admin");
                }
                return RedirectToAction("Index", "Dashboard");
            }

            // Data Passing between Controller and View using View Data
            ViewData["Title"] = "NoteWell";
            ViewData["Features"] = DataConstants.Features; // List of features
            About = "Lists · Checklists · Undo any change";

            // Passing the Data from the ViewBag
            ViewBag.FAQs = DataConstants.FAQs;

            return View();
        }

        // action method with content results
        [Route("robots.txt")]
        [AllowAnonymous]
        [HttpGet]
        public ContentResult RobotsTxt()
        {
            string txtrecord = """
                User-agent: *
                Disallow: 
                Disallow: /api
                Sitemap: https://localhost:7014/sitemap.xml
                """;
            // Return the content result
            return Content(txtrecord, MediaTypeNames.Text.Plain);
        }
    }
}
