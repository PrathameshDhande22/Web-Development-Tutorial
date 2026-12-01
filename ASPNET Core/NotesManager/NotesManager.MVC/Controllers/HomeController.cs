using Microsoft.AspNetCore.Mvc;
using NotesManager.Domain.Constants;
using NotesManager.Domain.StaticData;
using NotesManager.Services.Interfaces;
using System.Net.Mime;

namespace NotesManager.MVC.Controllers
{
    [ResponseCache(Duration = 3400)] // Setting the response cache for the entire controller
    public class HomeController : Controller
    {
        private readonly IEmailService emailService;

        public HomeController(IEmailService emailservice)
        {
            this.emailService = emailservice;
        }

        // You can even declare the property with attribute ViewData
        [ViewData]
        public string About { get; set; } = string.Empty;

        // Returning the View result
        public ViewResult Index()
        {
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
