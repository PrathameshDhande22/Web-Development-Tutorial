using Microsoft.AspNetCore.Mvc;
using NotesManager.Domain.DTO.Admin;
using NotesManager.Services.Interfaces;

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
            DashboardCountsDTO counts = await dashboardService.GetAdminDashboardCountsAsync();
            return View(counts);
        }
    }
}
