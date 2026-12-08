using NotesManager.Domain.Models.Account;

namespace NotesManager.Domain.DTO.User
{
    public class UserDTO : AccountUpdate
    {
        public int NotesCount { get; set; }
        public int AttachmentCount { get; set; }
        public DateTimeOffset LastSignedAt { get; set; }
    }
}
