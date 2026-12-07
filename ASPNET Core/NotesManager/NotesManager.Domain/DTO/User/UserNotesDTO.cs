namespace NotesManager.Domain.DTO.User
{
    public class UserNotesDTO
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public int NotesCount { get; set; }
        public DateTimeOffset JoinedAt { get; set; }
    }
}
