using System.Text.Json;

namespace NotesManager.Domain.Models.BackgroundTask
{
    public class BackgroundMessage
    {
        public Guid Id { get; set; }
        public string Type { get; set; } = string.Empty;
        public string Payload { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public int RetryCount { get; set; }

        public static BackgroundMessage Create<T>(string Type, T Payload)
        {
            return new BackgroundMessage()
            {
                Type = Type,
                CreatedAt = DateTime.UtcNow,
                Id = Guid.NewGuid(),
                Payload = JsonSerializer.Serialize(Payload)
            };
        }
    }
}
