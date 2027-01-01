using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using NotesManager.API.Authentication;
using NotesManager.API.Authentication.JwtBearer;
using NotesManager.API.OpenAPIDocumentTransformers;
using NotesManager.Data;
using NotesManager.Data.Models;
using NotesManager.Domain.Configurations;
using NotesManager.Infrastructure;
using NotesManager.Infrastructure.BackgroundTasks;
using NotesManager.Services;
using Scalar.AspNetCore;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Static assets file path
var assetsPath = Path.Combine(builder.Environment.ContentRootPath, "Assets");

// Configure the Db Context
builder.Services.AddNoteDbContext(builder.Configuration);

// Configuring the Identity as the IdentityCore
builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    // Configuring the options for the identity
    options.User.RequireUniqueEmail = true;

    // Customizing the password policy
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 8;
    options.Password.RequiredUniqueChars = 1;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequireUppercase = true;
    options.SignIn.RequireConfirmedEmail = true;
})
    .AddRoles<ApplicationRole>()
    .AddEntityFrameworkStores<NoteDbContext>()
    .AddDefaultTokenProviders()
    .AddSignInManager();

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
builder.Services.AddMemoryCache(options =>
{
    // Setting the size of the memory cache
    options.SizeLimit = 1024;
});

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

// Injecting the JWTSettings
builder.Services.AddOptions<JwtSettings>()
        .BindConfiguration(JwtSettings.Section)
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

// Get the Jwt Settings
JwtSettings settings = builder.Configuration.GetSection(JwtSettings.Section).Get<JwtSettings>()!;

// Registering the services for the jwt events
builder.Services.AddJwtEvents();

// Adding the authentication services for JWT
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.AutomaticRefreshInterval = TimeSpan.FromMinutes(10);
        options.IncludeErrorDetails = true;
        options.SaveToken = true;
        options.MapInboundClaims = false;
        // Validation parameter for jwt authentication
        options.TokenValidationParameters = new TokenValidationParameters()
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Secret)),
            ValidAudience = settings.Audience,
            ValidIssuer = settings.Issuer,
            ClockSkew = TimeSpan.Zero,
            RequireExpirationTime = true,
            NameClaimType = JwtRegisteredClaimNames.Name,
            RoleClaimType = ClaimTypes.Role
        };

        // Validate the Session is expired or not
        options.EventsType = typeof(SessionValidatorEvents);
    });

builder.Services.AddAuthorization();

// Injecting the application services
builder.Services.AddPrincipal();
builder.Services.AddBackgroundTasks();
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddFluentValidation();

// Adds the Health Check
builder.Services.AddHealthChecks()
        .AddDbContextCheck<NoteDbContext>("database");

// Adds the OpenAPI Support
builder.Services.AddOpenApi(options =>
{
    // Customizing the openapi document or registering the document
    options.AddDocumentTransformer<APIDocumentationTransformer>();

    // Security Bearer Document Transformer
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();

    options.AddOperationTransformer<BearerSecuritySchemeOperations>();
});

var app = builder.Build();

// Seeding the admin 
await app.SeedIdentity();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    // Configure developer exception page
    app.UseDeveloperExceptionPage();

    // Maps the OpenAPI endpoint
    app.MapOpenApi();

    // Maps the Scalar api documentation generator
    app.MapScalarApiReference("/api-docs", options =>
    {
        // Configure the Scalar api documentation
        options.Title = "NotesManager";

        // Adding the authentication to be used
        options.AddPreferredSecuritySchemes("Bearer")
               .AddHttpAuthentication("Bearer", configure =>
               {
                   configure.WithToken("ey");
               });
    });
}

// Http Forwarding headers
app.UseForwardedHeaders();

// Middleware component to log the http 
app.UseHttpLogging();

// Redirects request from HTTP to HTTPS
app.UseHttpsRedirection();

// Serve the static files
app.UseStaticFiles(new StaticFileOptions()
{
    RequestPath = "/assets",
    FileProvider = new PhysicalFileProvider(assetsPath)
});

// Response Caching
app.UseResponseCaching();
// Response Compression
app.UseResponseCompression();

// Health Check Middleware
app.MapHealthChecks("/health");

// Authentication and authorization
app.UseAuthentication();
app.UseAuthorization();

// Adds the controllers for mapping the request
app.MapControllers();

app.Run();
