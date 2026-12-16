using Amazon.Extensions.NETCore.Setup;
using Amazon.S3;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NotesManager.Abstractions.Services;
using NotesManager.Infrastructure.Services;

namespace NotesManager.Infrastructure
{
    /// <summary>
    /// Registers the services that talk to outside systems: Amazon S3, the SMTP server and Cloudflare Turnstile.
    /// </summary>
    public static class DependencyInjection
    {
        /// <summary>
        /// Registers the AWS client, the blob, email and captcha services.
        /// </summary>
        /// <param name="services">Service collection.</param>
        /// <param name="configuration">App configuration with the AWS section.</param>
        /// <returns>The same collection for chaining.</returns>
        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
        {
            // Get the default configuration for the AWS
            AWSOptions awsoptions = configuration.GetAWSOptions();

            // Add the Default AWS Option
            services.AddDefaultAWSOptions(awsoptions);

            // AWS Services
            services.AddAWSService<IAmazonS3>();

            // Registering the HttpClient
            services.AddHttpClient<IReCaptchaService, ReCaptchaService>(configure =>
            {
                // Configure the base url of the external api client
                configure.BaseAddress = new Uri("https://challenges.cloudflare.com/turnstile/");
                configure.Timeout = TimeSpan.FromMinutes(2);
            }).AddDefaultLogger();

            services.AddScoped<IBlobService, BlobService>();
            services.AddScoped<IEmailService, EmailService>();

            return services;
        }
    }
}
