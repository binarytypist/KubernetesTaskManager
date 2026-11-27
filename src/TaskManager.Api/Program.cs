// Imports the Models namespace.
// This gives access to TaskSettings.
using TaskManager.Api.Models;

// Imports the Services namespace.
// This gives access to InMemoryTaskStore and PodHealthService.
using TaskManager.Api.Services;


// Creates the ASP.NET Core application builder.
// args contains command-line arguments passed when starting the application.
// The builder configures services, configuration, logging and hosting.
var builder = WebApplication.CreateBuilder(args);


// Registers TaskSettings in the Dependency Injection container.
// GetSection() reads the configuration section named by TaskSettings.SectionName.
// Configure<T>() allows the application to inject IOptions<TaskSettings>
// wherever these settings are needed.
builder.Services.Configure<TaskSettings>(
    builder.Configuration.GetSection(TaskSettings.SectionName));


// Registers ASP.NET Core Problem Details services.
// Problem Details provides a standardized format for HTTP error responses.
// For example, HTTP 500 or HTTP 404 responses can contain structured error details.
builder.Services.AddProblemDetails();


// Registers MVC controller and view services.
// This enables the application to use controllers and Razor views.
builder.Services.AddControllersWithViews();


// Registers InMemoryTaskStore as a Singleton service.
// Singleton means ASP.NET Core creates only ONE instance
// and reuses it throughout the application's lifetime.
// Useful here because tasks should be shared between API requests.
builder.Services.AddSingleton<InMemoryTaskStore>();


// Registers PodHealthService as a Singleton service.
// One instance is shared across the application.
// This allows different requests to access the same health state.
builder.Services.AddSingleton<PodHealthService>();


// Builds the application using the registered services and configuration.
// After this point, the application pipeline can be configured.
var app = builder.Build();


// Adds exception-handling middleware.
// If an unhandled exception occurs during request processing,
// ASP.NET Core can generate a standardized Problem Details response.
app.UseExceptionHandler();


// Enables serving static files.
// For example: CSS, JavaScript, images and HTML files.
// These files are typically served from the wwwroot folder.
app.UseStaticFiles();


// Maps controller routes to HTTP endpoints.
// Incoming requests are matched to controller actions.
// For example: GET /api/tasks can execute a controller action.
app.MapControllers();


// Starts the web application and begins listening for HTTP requests.
// The application continues running until it is shut down.
app.Run();