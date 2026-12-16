using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NotesManager.Abstractions.BackgroundTasks;
using NotesManager.Abstractions.Services;
using NotesManager.Domain.Constants;
using NotesManager.Domain.Models.BackgroundTask;
using System.Text.Json;

namespace NotesManager.Infrastructure.BackgroundTasks
{
    // Creating the Background service
    public class BackgroundWorker : BackgroundService
    {
        // A failed message is put back on the queue at most these many times, then it is dropped and logged as an error
        private const int MaxRetryCount = 3;

        private readonly ILogger<BackgroundWorker> logger;
        private readonly IServiceScopeFactory serviceScopeFactory;
        private readonly IBackgroundTaskQueue queue;

        // Injecting the services in the Background worker
        public BackgroundWorker(ILogger<BackgroundWorker> logger, IServiceScopeFactory serviceScopeFactory, IBackgroundTaskQueue taskQueue)
        {
            this.logger = logger;
            this.serviceScopeFactory = serviceScopeFactory;
            this.queue = taskQueue;
        }

        // Implementing these method for execution
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("Starting the Execution of the Background Worker");
            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogInformation("Picking the new message from the queue");
                    // Getting the Message from the task queue. The stopping token ends the wait when the app shuts down
                    BackgroundMessage messagePicked = await queue.DequeueMessage(stoppingToken);
                    logger.LogInformation("Picked the Message from the Queue with Type as {Type}", messagePicked.Type);
                    logger.LogInformation("Picked at {DateTime}, Queued the Message at {QueueDateTime}", DateTime.UtcNow, messagePicked.CreatedAt);

                    await ProcessAsync(messagePicked, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // The app is shutting down, which is normal and not an error
                logger.LogInformation("Background Worker stopped because the application is shutting down");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occured when processing the request");
            }
        }

        private async Task ProcessAsync(BackgroundMessage message, CancellationToken cancellation = default)
        {
            try
            {
                logger.LogInformation("Processing the Message {Type} with ID={ID}", message.Type, message.Id);
                // Create the Scope
                await using var scope = serviceScopeFactory.CreateAsyncScope();

                switch (message.Type)
                {
                    case QueueMessage.Email:
                        logger.LogInformation("Getting the required Service for the Email");
                        IEmailService emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

                        EmailMessage? payload = JsonSerializer.Deserialize<EmailMessage>(message.Payload);

                        if (payload == null)
                        {
                            logger.LogInformation("While sending the email got the empty payload unable to serialize skipping");
                            break;
                        }

                        logger.LogInformation("Sending the email To {Email} for {Template}", payload.Email, payload.Template);
                        bool sent = await emailService.SendEmailAsync(payload.Email, payload.Subject, payload.Template, payload.PlaceHolders, cancellation);

                        if (sent)
                        {
                            logger.LogInformation("Email Sent to {Email} successfully", payload.Email);
                        }
                        else
                        {
                            logger.LogWarning("Failed to sent the email to {Email} for {Template}", payload.Email, payload.Template);
                            ScheduleRetry(message, cancellation);
                        }
                        break;

                    default:
                        throw new NotSupportedException($"Message Type {message.Type} is not supported");
                }
            }
            catch (JsonException jsex)
            {
                logger.LogError(jsex, "Error occured while deserializing the payload");
            }
            // Shutdown cancellation goes up to ExecuteAsync, which stops the loop
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Error occured while processing the background task for Type={Type}", message.Type);
            }
        }

        /// <summary>
        /// Puts a failed message back on the queue after a short wait, at most <see cref="MaxRetryCount"/> times.
        /// After the last retry the message is dropped and logged as an error.
        /// </summary>
        /// <param name="message">The message that failed.</param>
        /// <param name="stoppingToken">Stops the wait when the app shuts down.</param>
        private void ScheduleRetry(BackgroundMessage message, CancellationToken stoppingToken)
        {
            if (message.RetryCount >= MaxRetryCount)
            {
                logger.LogError("Dropping the message Type={Type} with ID={ID} after {RetryCount} retries", message.Type, message.Id, message.RetryCount);
                return;
            }

            message.RetryCount++;

            // Wait longer after each failure (10s, 20s, 30s), so a server that is down is not hit again straight away
            TimeSpan delay = TimeSpan.FromSeconds(10 * message.RetryCount);
            logger.LogInformation("Retry {RetryCount} of {MaxRetryCount} for the message ID={ID} in {Delay}", message.RetryCount, MaxRetryCount, message.Id, delay);

            // Not awaited on purpose: the worker is the only reader of the queue. If it waited here, no other
            // message would be sent meanwhile, and writing into a full queue from its own reader would never finish.
            _ = RequeueAfterDelayAsync(message, delay, stoppingToken);
        }

        /// <summary>
        /// Waits, then puts the message back on the queue. Never throws, because nobody awaits it.
        /// </summary>
        /// <param name="message">The message to retry.</param>
        /// <param name="delay">How long to wait first.</param>
        /// <param name="stoppingToken">Stops the wait when the app shuts down.</param>
        private async Task RequeueAfterDelayAsync(BackgroundMessage message, TimeSpan delay, CancellationToken stoppingToken)
        {
            try
            {
                await Task.Delay(delay, stoppingToken);
                await queue.QueueMessage(message, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                logger.LogWarning("The application stopped before the message ID={ID} could be retried", message.Id);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to put the message ID={ID} back on the queue", message.Id);
            }
        }
    }
}
