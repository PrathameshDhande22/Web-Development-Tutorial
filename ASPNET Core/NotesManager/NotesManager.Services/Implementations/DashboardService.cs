using Microsoft.Extensions.Logging;
using NotesManager.Data.Repositories;
using NotesManager.Domain.DTO.Admin;
using NotesManager.Services.Interfaces;

namespace NotesManager.Services.Implementations
{
    public class DashboardService : IDashboardService
    {
        private readonly ILogger<DashboardService> logger;
        private readonly DashboardRepository dashboardRepository;

        public DashboardService(ILogger<DashboardService> logger, DashboardRepository dashboardRepository)
        {
            this.logger = logger;
            this.dashboardRepository = dashboardRepository;
        }

        /// <inheritdoc/>
        public Task<DashboardCountsDTO> GetAdminDashboardCountsAsync()
        {
            return dashboardRepository.GetDashboardCountsAsync();
        }
    }
}
