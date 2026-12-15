using NotesManager.Domain.Models.BackgroundTask;

namespace NotesManager.Abstractions.BackgroundTasks
{
    public interface IBackgroundTaskQueue
    {
        /// <summary>
        /// Adds a message to the queue. Waits if the queue is full.
        /// </summary>
        /// <param name="message">The message to queue.</param>
        public Task QueueMessage(BackgroundMessage message);
        /// <summary>
        /// Takes the next message from the queue. Waits until one is available.
        /// </summary>
        public ValueTask<BackgroundMessage> DequeueMessage();
    }
}
