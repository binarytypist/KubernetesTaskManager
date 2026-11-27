// Defines the namespace for application models.
namespace TaskManager.Api.Models;

/// <summary>
/// Represents a task stored by the Task Manager API.
/// </summary>

// public: Accessible throughout the application.
// sealed: Prevents inheritance.
// record: A reference type designed primarily for storing data.
// Records provide value-based equality and useful built-in functionality.
public sealed record TaskItem(

    // Unique identifier for each task.
    // Guid is a globally unique identifier.
    Guid Id,

    // Task title.
    // string means this property must contain a string.
    string Title,

    // Task description.
    // ? means this property can contain a string or null.
    string? Description,

    // Indicates whether the task has been completed.
    // true = completed, false = not completed.
    bool IsCompleted,

    // Stores when the task was created.
    // DateTimeOffset includes date, time and UTC offset information.
    DateTimeOffset CreatedAt
);


/// <summary>
/// Request payload for creating a new task.
/// </summary>

// Represents the data that a client sends when creating a task.
// For example, through POST /api/tasks.
public sealed record CreateTaskRequest(

    // Title is required by default (assuming nullable reference types are enabled).
    string Title,

    // Description is optional.
    // If the client doesn't provide it, the default is null.
    string? Description = null,

    // Completion status is optional.
    // If the client doesn't provide it, the default is false.
    bool IsCompleted = false
);


/// <summary>
/// Configuration options bound from appsettings or Kubernetes ConfigMap environment variables.
/// </summary>

// Unlike the previous records, this is a regular class.
// It represents application configuration.
public sealed class TaskSettings
{
    // Defines the configuration section name.
    // This name is used to find the corresponding section in appsettings.json.
    public const string SectionName = "TaskSettings";

    // Application name.
    // Default value is "Task Manager API".
    // set allows configuration binding to assign a value.
    public string AppName { get; set; } = "Task Manager API";

    // Environment name, such as Development, Staging or Production.
    // Default value is Development.
    public string EnvironmentLabel { get; set; } = "Development";

    // Maximum number of tasks allowed in the application.
    // Default value is 100.
    public int MaxTasks { get; set; } = 100;
}


/// <summary>
/// Response payload returned by the health endpoint.
/// </summary>

// Represents the information returned when a client calls the health endpoint.
// It is a record because it primarily carries response data.
public sealed record HealthResponse(

    // Overall application health status.
    // Example: "Healthy" or "Unhealthy".
    string Status,

    // Name of the Kubernetes pod handling the request.
    string PodName,

    // Application name from TaskSettings.
    string AppName,

    // Current application environment.
    // Example: Development or Production.
    string Environment,

    // Version of the Docker image running inside the pod.
    string ImageVersion,

    // Maximum number of tasks allowed.
    int MaxTasks,

    // Current number of tasks stored in memory.
    int TaskCount,

    // Date and time when the health response was generated.
    DateTimeOffset Timestamp
);