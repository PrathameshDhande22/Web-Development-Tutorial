using Microsoft.Extensions.DependencyInjection;
using NotesManager.Abstractions.BackgroundTasks;

namespace NotesManager.Infrastructure.BackgroundTasks
{
    public static class BackgroundTasksExtensions
    {
        /// <summary>
        /// Registers the background task queue and the hosted worker that processes it.
        /// </summary>
        /// <param name="services">Service collection.</param>
        /// <returns>The same collection for chaining.</returns>
        public static IServiceCollection AddBackgroundTasks(this IServiceCollection services)
        {
            services.AddSingleton<IBackgroundTaskQueue, BackgroundTaskQueue>();
            services.AddHostedService<BackgroundWorker>();

            return services;
        }
    }
}
