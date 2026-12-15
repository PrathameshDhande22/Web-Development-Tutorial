using Microsoft.Extensions.Logging;
using NotesManager.Domain.Models.BackgroundTask;
using NotesManager.Infrastructure.Abstractions.BackgroundTasks;
using System.Threading.Channels;

namespace NotesManager.Infrastructure.BackgroundTasks
{
    // Create the queue by using the 
    public class BackgroundTaskQueue : IBackgroundTaskQueue
    {
        private readonly ILogger<BackgroundTaskQueue> _logger;
        private readonly Channel<BackgroundMessage> _channel;

        public BackgroundTaskQueue(ILogger<BackgroundTaskQueue> logger)
        {
            _logger = logger;

            // Create the bounded channel
            _channel = Channel.CreateBounded<BackgroundMessage>(new BoundedChannelOptions(100)
            {
                FullMode = BoundedChannelFullMode.Wait
            });
        }

        public async Task QueueMessage(BackgroundMessage message)
        {
            // Writing the message to the queue
            await _channel.Writer.WriteAsync(message);
        }

        public ValueTask<BackgroundMessage> DequeueMessage()
        {
            // Provides the reading the message from the queue
            return _channel.Reader.ReadAsync();
        }
    }
}
