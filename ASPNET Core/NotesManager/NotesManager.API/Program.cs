using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using NotesManager.Data;
using NotesManager.Domain.Configurations;
using NotesManager.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Configure the Db Context
builder.Services.AddNoteDbContext(builder.Configuration);

// Adds the Logging services
builder.Services.AddLogging(config =>
{
    config.AddConsole();
});
builder.Logging.AddConsole();

// Adding the required Services
builder.Services.AddDataServices();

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

// Health Check Middleware
app.MapHealthChecks("/health");

// Adds the controllers for mapping the request
app.MapControllers();

app.Run();
