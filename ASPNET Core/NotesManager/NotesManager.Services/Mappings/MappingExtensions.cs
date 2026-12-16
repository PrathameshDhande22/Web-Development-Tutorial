using NotesManager.Data.Models;
using NotesManager.Domain.DTO.Category;
using NotesManager.Domain.DTO.Note;
using NotesManager.Domain.DTO.User;

namespace NotesManager.Services.Mappings
{
    public static class MappingExtensions
    {
        /// <summary>
        /// Maps a category to its DTO.
        /// </summary>
        /// <param name="category">The category entity.</param>
        /// <returns>The category DTO.</returns>
        public static CategoryDTO ToDto(this Category category)
        {
            return new CategoryDTO()
            {
                Id = category.Id,
                Name = category.Name,
                Color = category.Color
            };
        }

        /// <summary>
        /// Maps an attachment to its DTO.
        /// </summary>
        /// <param name="attachment">The attachment entity.</param>
        /// <returns>The attachment DTO.</returns>
        public static NoteAttachmentDTO ToDto(this NoteAttachments attachment)
        {
            return new NoteAttachmentDTO()
            {
                Id = attachment.Id,
                FileName = attachment.Name,
                Size = attachment.Length,
                FilePath = attachment.FilePath,
                CreatedAt = attachment.CreatedAt,
                AttachMentType = attachment.Extension
            };
        }

        /// <summary>
        /// Maps a note to its DTO. The category and attachments are only filled when the query loaded them with Include.
        /// </summary>
        /// <param name="note">The note entity.</param>
        /// <returns>The note DTO.</returns>
        public static NoteDTO ToDto(this Note note)
        {
            return new NoteDTO()
            {
                Id = note.Id,
                Title = note.Title,
                Description = note.Description,
                Status = note.Status,
                CategoryId = note.CategoryId,
                Pinned = note.Pinned,
                CreatedAt = note.CreatedAt,
                UpdatedAt = note.UpdatedAt,
                Category = note.Category is null ? null! : note.Category.ToDto(),
                Attachments = note.Attachments.Select(a => a.ToDto()).ToList()
            };
        }

        /// <summary>
        /// Maps a user to its DTO. The roles are only filled when the query loaded UserRoles with their Role.
        /// </summary>
        /// <param name="user">The user entity.</param>
        /// <returns>The user DTO.</returns>
        public static UserDTO ToDto(this ApplicationUser user)
        {
            return user.ToUserDto<UserDTO>();
        }

        /// <summary>
        /// Maps a user to its DTO with the claims. The claims are only filled when the query loaded them.
        /// </summary>
        /// <param name="user">The user entity.</param>
        /// <returns>The user DTO with the claims.</returns>
        public static UserClaimsDTO ToClaimsDto(this ApplicationUser user)
        {
            UserClaimsDTO userDTO = user.ToUserDto<UserClaimsDTO>();
            userDTO.Claims = user.Claims.Select(c => c.ToClaim()).ToList();
            return userDTO;
        }

        /// <summary>
        /// Fills the fields that every user DTO has. Generic, so UserDTO and UserClaimsDTO share it.
        /// </summary>
        /// <typeparam name="T">UserDTO or a class that inherits it.</typeparam>
        /// <param name="user">The user entity.</param>
        /// <returns>The DTO with the common fields filled.</returns>
        private static T ToUserDto<T>(this ApplicationUser user) where T : UserDTO, new()
        {
            return new T()
            {
                Id = user.Id,
                Email = user.Email!,
                FullName = user.FullName,
                JoinedAt = user.CreatedAt.DateTime,
                LastSignedAt = user.LastLoginAt,
                Roles = user.UserRoles.Select(r => r.Role.Name!).ToList()
            };
        }
    }
}
