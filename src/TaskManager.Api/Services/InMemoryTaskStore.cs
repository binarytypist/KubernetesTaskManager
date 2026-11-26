using Microsoft.Extensions.Options;
using TaskManager.Api.Models;

namespace TaskManager.Api.Services;

/// <summary>
/// Thread-safe in-memory store for tasks.
/// </summary>
public sealed class InMemoryTaskStore
{
    private readonly Dictionary<Guid, TaskItem> _tasks = new();
    private readonly Lock _lock = new();
    private readonly IOptionsMonitor<TaskSettings> _settings;

    public InMemoryTaskStore(IOptionsMonitor<TaskSettings> settings)
    {
        _settings = settings;
        SeedInitialTasks();
    }

    public IReadOnlyList<TaskItem> GetAll()
    {
        lock (_lock)
        {
            return _tasks.Values
                .OrderBy(t => t.CreatedAt)
                .ToArray();
        }
    }

    public TaskItem? GetById(Guid id)
    {
        lock (_lock)
        {
            return _tasks.GetValueOrDefault(id);
        }
    }

    public int Count
    {
        get
        {
            lock (_lock)
            {
                return _tasks.Count;
            }
        }
    }

    public (TaskItem? Created, string? Error) Create(CreateTaskRequest request)
    {
        var trimmedTitle = request.Title.Trim();

        lock (_lock)
        {
            var maxTasks = _settings.CurrentValue.MaxTasks;
            if (_tasks.Count >= maxTasks)
            {
                return (null, $"Task limit of {maxTasks} reached. Delete an existing task or increase TaskSettings__MaxTasks.");
            }

            var item = new TaskItem(
                Id: Guid.NewGuid(),
                Title: trimmedTitle,
                Description: string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
                IsCompleted: request.IsCompleted,
                CreatedAt: DateTimeOffset.UtcNow);

            _tasks[item.Id] = item;
            return (item, null);
        }
    }

    public bool Delete(Guid id)
    {
        lock (_lock)
        {
            return _tasks.Remove(id);
        }
    }

    private void SeedInitialTasks()
    {
        var now = DateTimeOffset.UtcNow;
        var first = new TaskItem(
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            "Run TaskManager in Kubernetes",
            "Verify GET /tasks and GET /health inside a Pod.",
            false,
            now.AddMinutes(-2));

        var second = new TaskItem(
            Guid.Parse("22222222-2222-2222-2222-222222222222"),
            "Test replica load balancing",
            "Refresh /health multiple times to see different Pod hostnames respond.",
            false,
            now.AddMinutes(-1));

        _tasks[first.Id] = first;
        _tasks[second.Id] = second;
    }
}
