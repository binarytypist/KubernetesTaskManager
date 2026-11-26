using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using TaskManager.Api.Models;
using TaskManager.Api.Services;

namespace TaskManager.Api.Controllers;

/// <summary>
/// Serves the interactive task dashboard UI.
/// </summary>
public sealed class DashboardController(
    IOptionsSnapshot<TaskSettings> settings,
    PodHealthService podHealth) : Controller
{
    [HttpGet("/")]
    public IActionResult Index()
    {
        var current = settings.Value;
        var model = new DashboardViewModel(
            AppName: current.AppName,
            Environment: current.EnvironmentLabel,
            ImageVersion: podHealth.ImageVersion,
            MaxTasks: current.MaxTasks,
            PodName: podHealth.PodName);

        return View(model);
    }
}
