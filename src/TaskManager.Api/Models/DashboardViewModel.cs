// Defines the namespace where this model belongs.
namespace TaskManager.Api.Models;

/// <summary>
/// View model rendered by the dashboard page.
/// </summary>

// public: Accessible from other parts of the application.
// sealed: Prevents other classes from inheriting from this record.
// record: A data-oriented reference type with value-based equality.
public sealed record DashboardViewModel(

    // Application name displayed on the dashboard.
    string AppName,

    // Current environment, for example Development, Staging or Production.
    string Environment,

    // Docker image version running inside the Kubernetes pod.
    string ImageVersion,

    // Maximum number of tasks allowed by the application configuration.
    int MaxTasks,

    // Hostname of the pod currently serving the request.
    string PodName
);