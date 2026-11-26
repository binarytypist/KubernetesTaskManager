using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using TaskManager.Api.Models;
using TaskManager.Api.Services;

namespace TaskManager.Api.Controllers;

/// <summary>
/// Health and liveness-probe endpoints for Kubernetes monitoring.
/// </summary>
[ApiController]
[Route("health")]
public sealed class HealthController(
    IOptionsSnapshot<TaskSettings> settings,
    InMemoryTaskStore store,
    PodHealthService podHealth) : ControllerBase
{
    [HttpGet]
    public ActionResult<HealthResponse> Get()
    {
        var current = settings.Value;
        var isHealthy = podHealth.IsHealthy;

        var payload = new HealthResponse(
            Status: isHealthy ? "Healthy" : "Unhealthy",
            PodName: podHealth.PodName,
            AppName: current.AppName,
            Environment: current.EnvironmentLabel,
            ImageVersion: podHealth.ImageVersion,
            MaxTasks: current.MaxTasks,
            TaskCount: store.Count,
            Timestamp: DateTimeOffset.UtcNow);

        return isHealthy
            ? Ok(payload)
            : StatusCode(StatusCodes.Status503ServiceUnavailable, payload);
    }

    [HttpPost("simulate-failure")]
    public IActionResult SimulateFailure()
    {
        podHealth.MarkUnhealthy();
        return Ok(new
        {
            message = $"Pod '{podHealth.PodName}' marked unhealthy. Kubernetes livenessProbe will restart this container.",
            podName = podHealth.PodName
        });
    }
}
