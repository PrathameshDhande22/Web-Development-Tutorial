using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// Add the Controllers only
builder.Services.AddControllers();

// Adds the OpenAPI Support
builder.Services.AddOpenApi();

var app = builder.Build();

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

app.UseHttpsRedirection();

app.UseAuthorization();

// Adds the controllers for mapping the request
app.MapControllers();

app.Run();
