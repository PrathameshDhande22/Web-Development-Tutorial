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
                    // Getting the Message from the task queue
                    BackgroundMessage messagePicked = await queue.DequeueMessage();
                    logger.LogInformation("Picked the Message from the Queue with Type as {Type}", messagePicked.Type);
                    logger.LogInformation("Picked at {DateTime}, Queued the Message at {QueueDateTime}", DateTime.UtcNow, messagePicked.CreatedAt);

                    await ProcessAsync(messagePicked, stoppingToken);
                }
            }
            catch (TaskCanceledException tex)
            {
                logger.LogError(tex, "Operation Cancelled Error occured while processing the request");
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
                        bool sent = await emailService.SendEmailAsync(payload.Email, payload.Subject, payload.Template, payload.PlaceHolders);

                        if (sent)
                        {
                            logger.LogInformation("Email Sent to {Email} successfully", payload.Email);
                        }
                        else
                        {
                            logger.LogWarning("Failed to sent the email to {Email} for {Template}", payload.Email, payload.Template);
                            await queue.QueueMessage(message);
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
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occured while processing the background task for Type={Type}", message.Type);
            }
        }
    }
}
