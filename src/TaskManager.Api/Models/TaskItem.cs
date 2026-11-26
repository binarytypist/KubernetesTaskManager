namespace TaskManager.Api.Models;

/// <summary>
/// Represents a task stored by the Task Manager API.
/// </summary>
public sealed record TaskItem(
    Guid Id,
    string Title,
    string? Description,
    bool IsCompleted,
    DateTimeOffset CreatedAt);

/// <summary>
/// Request payload for creating a new task.
/// </summary>
public sealed record CreateTaskRequest(
    string Title,
    string? Description = null,
    bool IsCompleted = false);

/// <summary>
/// Configuration options bound from appsettings or Kubernetes ConfigMap environment variables.
/// </summary>
public sealed class TaskSettings
{
    public const string SectionName = "TaskSettings";

    public string AppName { get; set; } = "Task Manager API";
    public string EnvironmentLabel { get; set; } = "Development";
    public int MaxTasks { get; set; } = 100;
}

/// <summary>
/// Response payload returned by the health endpoint.
/// </summary>
public sealed record HealthResponse(
    string Status,
    string PodName,
    string AppName,
    string Environment,
    string ImageVersion,
    int MaxTasks,
    int TaskCount,
    DateTimeOffset Timestamp);
