using Microsoft.EntityFrameworkCore;
using NotesManager.Data.Configuration;
using NotesManager.Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NotesManager.Data.Models
{
    [EntityTypeConfiguration(typeof(NoteConfiguration))]
    public class Note
    {
        [Key]
        public int Id { get; set; }

        [MaxLength(100)]
        [Column(Order = 4)]
        public string Title { get; set; } = string.Empty;

        [Column(Order = 5)]
        public string? Description { get; set; } = string.Empty;

        [Column(Order = 6)]
        public NoteStatus Status { get; set; }

        [Column(Order = 3)]
        public int CategoryId { get; set; }

        [Column(Order = 7)]
        public bool Pinned { get; set; }

        [Column(Order = 2)]
        public int UserId { get; set; }

        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset? UpdatedAt { get; set; }

        // Navigational Properties
        public Category Category { get; set; } = null!;
        public ICollection<NoteHistory> History { get; set; } = new List<NoteHistory>();
        public ICollection<NoteAttachments> Attachments { get; set; } = new List<NoteAttachments>();
    }
}
