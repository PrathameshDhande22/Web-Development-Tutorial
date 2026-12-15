using Microsoft.Extensions.DependencyInjection;
using NotesManager.Infrastructure.Abstractions.BackgroundTasks;

namespace NotesManager.Infrastructure.BackgroundTasks
{
    public static class BackgroundTasksExtensions
    {
        // Extension method for adding the background task and queue
        public static IServiceCollection AddBackgroundTasks(this IServiceCollection services)
        {
            services.AddSingleton<IBackgroundTaskQueue, BackgroundTaskQueue>();
            services.AddHostedService<BackgroundWorker>();

            return services;
        }
    }
}
