using FluentValidation;
using Microsoft.AspNetCore.Identity;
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
            services.AddScoped<AuthRepository>();

            // register the Unit of work
            services.AddScoped<IUnitOfWork, UnitOfWork>();

            return services;
        }

        /// <summary>
        /// Registers the application services (notes, auth, users, etc.).
        /// The blob, email and captcha services are in NotesManager.Infrastructure.
        /// </summary>
        /// <param name="services">Service collection.</param>
        /// <returns>The same collection for chaining.</returns>
        public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {
            services.AddScoped<ICurrentUserService, CurrentUserService>();
            services.AddScoped<ICategoryService, CategoryService>();
            services.AddScoped<INoteService, NoteService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IAuthTokenService, AuthTokenService>();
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
