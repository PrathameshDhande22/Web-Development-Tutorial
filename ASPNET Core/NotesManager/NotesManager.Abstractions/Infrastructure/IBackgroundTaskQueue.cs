using NotesManager.Domain.Models.BackgroundTask;

namespace NotesManager.Abstractions.BackgroundTasks
{
    public interface IBackgroundTaskQueue
    {
        public Task QueueMessage(BackgroundMessage message);
        public ValueTask<BackgroundMessage> DequeueMessage();
    }
}
