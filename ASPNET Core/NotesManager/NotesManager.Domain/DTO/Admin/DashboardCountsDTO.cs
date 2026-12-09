namespace NotesManager.Domain.DTO.Admin
{
    public class DashboardCountsDTO
    {
        public int Users { get; set; }
        public int Notes { get; set; }
        public int Categories { get; set; }
        public int Attachments { get; set; }
        public long TotalSize { get; set; }
    }
}
