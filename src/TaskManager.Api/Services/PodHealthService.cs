/// <summary>
/// Tracks pod runtime metadata and simulated liveness state for Kubernetes probes.
/// </summary>
// Defines the namespace where this service belongs.
namespace TaskManager.Api.Services;

// XML documentation comment describing the purpose of this class.
/// <summary>
/// Tracks pod runtime metadata and simulated liveness state for Kubernetes probes.
/// </summary>

// public: Accessible from other classes.
// sealed: Prevents other classes from inheriting from this class.
public sealed class PodHealthService
{
    // Private field that stores the health status.
    // Initially, the pod is considered healthy.
    private bool _isHealthy = true;

    // Public read-only property.
    // Environment.MachineName returns the hostname of the running machine.
    // In Kubernetes, this normally corresponds to the pod name.
    public string PodName => Environment.MachineName;

    // Gets the IMAGE_VERSION environment variable.
    // If the variable is missing (null), use "local" as the default.
    // { get; } means this property cannot be reassigned after initialization.
    public string ImageVersion { get; } =
        Environment.GetEnvironmentVariable("IMAGE_VERSION") ?? "local";

    // Public read-only property that returns the current health status.
    // Volatile.Read ensures other threads observe the latest published value.
    // ref _isHealthy passes a reference to the actual field.
    public bool IsHealthy => Volatile.Read(ref _isHealthy);

    // Method to mark the pod as unhealthy.
    // Volatile.Write updates the field in a thread-safe manner.
    // After this method executes, IsHealthy returns false.
    public void MarkUnhealthy() => Volatile.Write(ref _isHealthy, false);
}