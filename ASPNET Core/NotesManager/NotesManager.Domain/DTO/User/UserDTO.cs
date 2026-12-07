namespace NotesManager.Domain.DTO.User
{
    public class UserDTO
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public List<string> Role { get; set; } = new List<string>();
        public int NotesCount { get; set; }
        public int AttachmentCount { get; set; }
        public DateTimeOffset JoinedAt { get; set; }
        public DateTimeOffset LastSignedAt { get; set; }
    }
}
