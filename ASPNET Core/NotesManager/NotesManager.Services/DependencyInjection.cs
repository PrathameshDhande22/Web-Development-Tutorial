using Amazon.Extensions.NETCore.Setup;
using Amazon.S3;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NotesManager.Abstractions.Services;
using NotesManager.Data;
using NotesManager.Data.Interfaces;
using NotesManager.Data.Models;
using NotesManager.Data.Repositories;
using NotesManager.Services.Common;
using NotesManager.Services.Implementations;
using NotesManager.Services.Validators;

namespace NotesManager.Services
{
    /// <summary>
    /// Injects the Required Services and Repository in the Application
    /// </summary>
    public static class DependencyInjection
    {
        /// <summary>
        /// Registers the repositories and the unit of work.
        /// </summary>
        /// <param name="services">Service collection.</param>
        /// <returns>The same collection for chaining.</returns>
        public static IServiceCollection AddDataServices(this IServiceCollection services)
        {
            // Injecting the Repository as scoped only
            services.AddScoped<CategoryRepository>();
            services.AddScoped<NoteRepository>();
            services.AddScoped<UsersRepository>();
            services.AddScoped<DashboardRepository>();

            // register the Unit of work
            services.AddScoped<IUnitOfWork, UnitOfWork>();

            return services;
        }

        /// <summary>
        /// Registers the application services (notes, auth, email, blob, etc.).
        /// </summary>
        /// <param name="services">Service collection.</param>
        /// <returns>The same collection for chaining.</returns>
        public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {
            // Registering the HttpClient
            services.AddHttpClient<IReCaptchaService, ReCaptchaService>(configure =>
            {
                // Configure the base url of the external api client
                configure.BaseAddress = new Uri("https://challenges.cloudflare.com/turnstile/");
                configure.Timeout = TimeSpan.FromMinutes(2);
            }).AddDefaultLogger();

            services.AddScoped<ICurrentUserService, CurrentUserService>();
            services.AddScoped<ICategoryService, CategoryService>();
            services.AddScoped<INoteService, NoteService>();
            services.AddScoped<IBlobService, BlobService>();
            services.AddScoped<IEmailService, EmailService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IDashboardService, DashboardService>();

            return services;
        }

        /// <summary>
        /// Registers all FluentValidation validators from this assembly.
        /// </summary>
        /// <param name="services">Service collection.</param>
        /// <returns>The same collection for chaining.</returns>
        public static IServiceCollection AddFluentValidation(this IServiceCollection services)
        {
            // Registering the validator and injecting
            services.AddValidatorsFromAssemblyContaining<RegisterValidator>();

            return services;
        }

        /// <summary>
        /// Registers the AWS options and the S3 client from configuration.
        /// </summary>
        /// <param name="services">Service collection.</param>
        /// <param name="configuration">App configuration with the AWS section.</param>
        /// <returns>The same collection for chaining.</returns>
        public static IServiceCollection AddAWSRequiredServices(this IServiceCollection services, IConfiguration configuration)
        {
            // Get the default configuration for the AWS
            AWSOptions awsoptions = configuration.GetAWSOptions();

            // Add the Default AWS Option
            services.AddDefaultAWSOptions(awsoptions);

            // AWS Services
            services.AddAWSService<IAmazonS3>();

            return services;
        }

        /// <summary>
        /// Registers the custom claims principal factory so user claims appear in the cookie.
        /// </summary>
        /// <param name="services">Service collection.</param>
        /// <returns>The same collection for chaining.</returns>
        public static IServiceCollection AddPrincipal(this IServiceCollection services)
        {
            services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>, NotesManagerClaimsPrincipal>();
            return services;
        }
    }
}
