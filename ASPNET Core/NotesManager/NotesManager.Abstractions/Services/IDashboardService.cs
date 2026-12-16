using NotesManager.Domain.DTO.Admin;

namespace NotesManager.Abstractions.Services
{
    public interface IDashboardService
    {
        /// <summary>
        /// Gets the total users, categories, notes and attachments.
        /// </summary>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public Task<DashboardCountsDTO> GetAdminDashboardCountsAsync(CancellationToken cancellationToken = default);
    }
}
