using NotesManager.Domain.DTO.Admin;

namespace NotesManager.Services.Interfaces
{
    public interface IDashboardService
    {
        /// <summary>
        /// Gets the total users, categories, notes and attachments.
        /// </summary>
        public Task<DashboardCountsDTO> GetAdminDashboardCountsAsync();
    }
}
