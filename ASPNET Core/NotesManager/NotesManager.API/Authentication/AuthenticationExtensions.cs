using NotesManager.API.Authentication.JwtBearer;

namespace NotesManager.API.Authentication
{
    public static class AuthenticationExtensions
    {
        public static IServiceCollection AddJwtEvents(this IServiceCollection services)
        {
            services.AddScoped<SessionValidatorEvents>();
            return services;
        }
    }
}
