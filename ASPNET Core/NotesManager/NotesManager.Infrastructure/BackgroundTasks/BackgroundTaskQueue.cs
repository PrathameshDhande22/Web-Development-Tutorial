using Microsoft.Extensions.Logging;
using NotesManager.Abstractions.BackgroundTasks;
using NotesManager.Domain.Models.BackgroundTask;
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

        /// <inheritdoc/>
        public async Task QueueMessage(BackgroundMessage message, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Queuing the message for Type={Type}", message.Type);

            // Writing the message to the queue
            await _channel.Writer.WriteAsync(message, cancellationToken);
        }

        /// <inheritdoc/>
        public ValueTask<BackgroundMessage> DequeueMessage(CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Reading the message from the Queue");
            // Provides the reading the message from the queue
            // The token lets the wait stop when the app shuts down
            return _channel.Reader.ReadAsync(cancellationToken);
        }
    }
}
