using Microsoft.AspNetCore.Mvc;
using NotesManager.Abstractions.Services;
using NotesManager.Domain.DTO.Admin;

namespace NotesManager.MVC.ViewComponents
{
    [ViewComponent]
    public class AdminDashboardStats : ViewComponent
    {
        private readonly ILogger<AdminDashboardStats> logger;
        private readonly IDashboardService dashboardService;

        public AdminDashboardStats(ILogger<AdminDashboardStats> logger, IDashboardService dashboardService)
        {
            this.logger = logger;
            this.dashboardService = dashboardService;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            DashboardCountsDTO counts = await dashboardService.GetAdminDashboardCountsAsync(HttpContext.RequestAborted);
            return View(counts);
        }
    }
}
