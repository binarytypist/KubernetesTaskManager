namespace TaskManager.Api.Services;

/// <summary>
/// Tracks pod runtime metadata and simulated liveness state for Kubernetes probes.
/// </summary>
public sealed class PodHealthService
{
    private bool _isHealthy = true;

    public string PodName => Environment.MachineName;

    public string ImageVersion { get; } =
        Environment.GetEnvironmentVariable("IMAGE_VERSION") ?? "local";

    public bool IsHealthy => Volatile.Read(ref _isHealthy);

    public void MarkUnhealthy() => Volatile.Write(ref _isHealthy, false);
}
