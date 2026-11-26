using TaskManager.Api.Models;
using TaskManager.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<TaskSettings>(
    builder.Configuration.GetSection(TaskSettings.SectionName));
builder.Services.AddProblemDetails();
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<InMemoryTaskStore>();
builder.Services.AddSingleton<PodHealthService>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStaticFiles();
app.MapControllers();

app.Run();
