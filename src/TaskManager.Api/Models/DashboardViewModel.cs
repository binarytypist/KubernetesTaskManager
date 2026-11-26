namespace TaskManager.Api.Models;

/// <summary>
/// View model rendered by the dashboard page.
/// </summary>
public sealed record DashboardViewModel(
    string AppName,
    string Environment,
    string ImageVersion,
    int MaxTasks,
    string PodName);
