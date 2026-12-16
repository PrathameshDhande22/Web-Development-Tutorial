using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using NotesManager.Data;
using NotesManager.Data.Models;
using NotesManager.Domain.Configurations;
using NotesManager.Domain.Constants;
using NotesManager.Infrastructure;
using NotesManager.Infrastructure.BackgroundTasks;
using NotesManager.MVC.Filters;
using NotesManager.MVC.HealthChecks;
using NotesManager.MVC.ModelBinders;
using NotesManager.MVC.RouteConstraints;
using NotesManager.Services;
using System.Net.Mime;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// Adding the DbContext
builder.Services.AddNoteDbContext(builder.Configuration);

// Configuring the Identity
builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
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
    // Add the EF core implementation of Identity
    .AddEntityFrameworkStores<NoteDbContext>()
    // Default token provider  By default the email verification token is valid for 24 hours
    .AddDefaultTokenProviders();

// Adding the custom Principal
builder.Services.AddPrincipal();

// Configuring the data provider options or any tokens to valid for 5 minutes only
builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
{
    options.TokenLifespan = TimeSpan.FromMinutes(5);
});

// Configuring the application cookie
builder.Services.ConfigureApplicationCookie(options =>
{
    // Setting the loginpath which adds the return url
    options.LoginPath = "/Login";
    options.LogoutPath = "/LogOut";

    // Setting the Cookie Name
    options.Cookie.Name = "NotesManager.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    // Lax (not Strict) so the auth cookie is sent on the top-level redirect
    // returning from an external provider (Google) callback
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;

    // setting the access denied by tracking the events
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

// Configuring the Security stamp options
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.FromMinutes(5);
});

// Configuring the External Login Provider works as the Oauth Client
builder.Services.AddAuthentication()
    .AddGoogle(options =>
    {
        // Providing the Google client id and client secret
        options.ClientId = builder.Configuration["Google:ClientId"] ?? string.Empty;
        options.ClientSecret = builder.Configuration["Google:ClientSecret"] ?? string.Empty;

        // Customize the Callback Path
        options.CallbackPath = new PathString("/auth/google-callback");
    });

// Configuring the authorization policy
builder.Services.AddAuthorization(configure =>
{
    // Add the new policy
    configure.AddPolicy(PolicyNames.Export, policy =>
    {
        // Policy requires these claim with user role
        policy.RequireClaim(ClaimNameTypes.Permission, ClaimValues.ExportNotes);
        policy.RequireRole(RoleNames.User);
    });
});

// Adds the Logging services
builder.Services.AddLogging(config =>
{
    config.AddConsole();
});

builder.Logging.AddConsole();

// Adds the HttpContextAccessor
builder.Services.AddHttpContextAccessor();

// Add the memory cache
builder.Services.AddMemoryCache();

// Add the Response caching
builder.Services.AddResponseCaching();

// Add the Session configuration
builder.Services.AddSession(configure =>
{
    // Settings these as the cookie in the browser with some restrictions
    configure.Cookie.Name = "NotesManager.Session";
    configure.Cookie.IsEssential = true;
    configure.IdleTimeout = TimeSpan.FromMinutes(1);
    configure.Cookie.HttpOnly = true;
});

// Add services to the container.
builder.Services.AddControllersWithViews(config =>
{
    // Register the newly created model binder
    config.ModelBinderProviders.Insert(0, new CommaSeparatedModelBinderProvider());
});

// Registering the custom Route Constraint
builder.Services.AddRouting(options =>
{
    // Registered with notestatus
    options.ConstraintMap.Add("notestatus", typeof(NoteStatusConstraint));
});

// Injecting the Setting and Configuration classes to map
builder.Services.AddOptions<EmailSettings>()
    .BindConfiguration(EmailSettings.Section)
    .ValidateDataAnnotations() // Validate the data annotations on the EmailSettings class
    .ValidateOnStart(); // Validate the configuration on application startup

// Options validating for the ReCaptcha
builder.Services.Configure<ReCaptchaSettings>(builder.Configuration.GetSection(ReCaptchaSettings.Section));

// Configure the Forwarded Header Options
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

// http logging services
builder.Services.AddHttpLogging();

// health checks
builder.Services.AddHealthChecks()
        // Checking the Db Health Check
        .AddDbContextCheck<NoteDbContext>("database")
        // Adding the custom health check for S3
        .AddCheck<S3HealthCheck>("amazonS3");

// Configure the Antiforgery token
builder.Services.AddAntiforgery(setup =>
{
    // set the custom from field name
    setup.FormFieldName = "CSRFToken";
    setup.Cookie.Name = "NotesManager.CSRF";
    setup.HeaderName = "X-CSRF-Token";
});

// Injecting the custom filter
builder.Services.AddScoped<ApiExceptionFilter>();

// Add the services and database related services
builder.Services.AddInfrastructureServices(builder.Configuration);
// Calling the extension method of the Background tasks
builder.Services.AddBackgroundTasks();
builder.Services.AddDataServices();
builder.Services.AddApplicationServices();
builder.Services.AddFluentValidation();

var app = builder.Build();

// Seeding the admin 
await app.SeedIdentity();

// Http Forwarding headers
app.UseForwardedHeaders();

// Middleware component to log the http 
app.UseHttpLogging();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

// configure the Health checks
app.UseHealthChecks(new PathString("/healthy"), new HealthCheckOptions()
{
    // Returning the custom response
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = MediaTypeNames.Application.Json;
        var response = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(s => new
            {
                name = s.Key,
                status = s.Value.Status.ToString(),
                description = s.Value.Description
            }).ToList()
        };

        await JsonSerializer.SerializeAsync(context.Response.Body, response);
    }
});

// Adds the Status code pages middleware 
//app.UseStatusCodePagesWithRedirects("/Error"); // here redirect will be happen to the client side
app.UseStatusCodePagesWithReExecute("/Error", "?statuscode={0}"); // These will redirect and execute the error controller internally without redirecting to the client side

// add the response caching middleware components
app.UseResponseCaching();

// Authorization and Authentication
app.UseAuthentication();
app.UseAuthorization();

// Enable to use the Session : Remember the Middleware ordering
app.UseSession();

app.MapStaticAssets();

// Configuring the Area Routing
app.MapAreaControllerRoute(
    name: "Admin", // Specify the route name
    areaName: "Admin", // Specify the Area name
    pattern: "Admin/{action=Index}/{id?}", // specify the routing pattern
    defaults: new { controller = "Admin" }
);

// These is the Default Routing
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
