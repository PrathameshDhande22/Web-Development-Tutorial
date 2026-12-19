using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using NotesManager.Data;
using NotesManager.Data.Models;
using NotesManager.Domain.Configurations;
using NotesManager.Infrastructure;
using NotesManager.Infrastructure.BackgroundTasks;
using NotesManager.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Configure the Db Context
builder.Services.AddNoteDbContext(builder.Configuration);

// Configure the Identity Framework
builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
{
    options.User.RequireUniqueEmail = true;

    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 8;
    options.Password.RequiredUniqueChars = 1;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequireUppercase = true;
    options.SignIn.RequireConfirmedEmail = true;
})
    .AddEntityFrameworkStores<NoteDbContext>()
    .AddDefaultTokenProviders();

// Add services to the container.
builder.Services.AddDataServices();
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddApplicationServices();
builder.Services.AddPrincipal();
builder.Services.AddFluentValidation();

// Adds the Logging services
builder.Services.AddLogging(config =>
{
    config.AddConsole();
});
builder.Logging.AddConsole();

// Add the Controllers only
builder.Services.AddControllers();

// Add the Memory Cache Services
builder.Services.AddMemoryCache();

// Adds the Data Protection Services
builder.Services.AddDataProtection();

// Adds the Response Caching
builder.Services.AddResponseCaching();

// Configure the DateProtection for Identity Framework
builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
{
    options.TokenLifespan = TimeSpan.FromHours(12);
});

// Servics required for HTTP Context Accessor
builder.Services.AddHttpContextAccessor();

// Add the Background Tasks
builder.Services.AddBackgroundTasks();

// Injecting the Setting and Configuration classes to map
builder.Services.AddOptions<EmailSettings>()
    .BindConfiguration(EmailSettings.Section)
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Options validating for the ReCaptcha
builder.Services.Configure<ReCaptchaSettings>(builder.Configuration.GetSection(ReCaptchaSettings.Section));

// Configure the Forwarded Header Options
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

// Services for the Response Compression
builder.Services.AddResponseCompression();

// http logging services
builder.Services.AddHttpLogging();

// Adds the Health Check
builder.Services.AddHealthChecks()
        .AddDbContextCheck<NoteDbContext>("database");

// Adds the OpenAPI Support
builder.Services.AddOpenApi();

var app = builder.Build();

// Seeding the admin 
await app.SeedIdentity();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    // Maps the OpenAPI endpoint
    app.MapOpenApi();

    // Maps the Scalar api documentation generator
    app.MapScalarApiReference("/api-docs", options =>
    {
        // Configure the Scalar api documentation
        options.Title = "NotesManager";
    });
}

// Http Forwarding headers
app.UseForwardedHeaders();

// Middleware component to log the http 
app.UseHttpLogging();

// Redirects request from HTTP to HTTPS
app.UseHttpsRedirection();

// Response Caching
app.UseResponseCaching();
// Response Compression
app.UseResponseCompression();

// Enables the Authentication and Authorization
app.UseAuthentication();
app.UseAuthorization();

// Adds the controllers for mapping the request
app.MapControllers();

app.Run();
