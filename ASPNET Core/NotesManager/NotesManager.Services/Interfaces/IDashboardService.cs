using NotesManager.Domain.DTO.Admin;

namespace NotesManager.Services.Interfaces
{
    public interface IDashboardService
    {
        public Task<DashboardCountsDTO> GetAdminDashboardCountsAsync();
    }
}
