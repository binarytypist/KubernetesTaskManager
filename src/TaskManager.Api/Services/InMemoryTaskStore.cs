// Provides access to IOptionsMonitor<T>.
// This is used to read application configuration settings.
using Microsoft.Extensions.Options;

// Imports TaskItem, TaskSettings and CreateTaskRequest.
using TaskManager.Api.Models;


// Defines the namespace where this service belongs.
namespace TaskManager.Api.Services;

/// <summary>
/// Thread-safe in-memory store for tasks.
/// </summary>

// public: Other classes can access this service.
// sealed: Other classes cannot inherit from this class.
public sealed class InMemoryTaskStore
{
    // Dictionary stores tasks using Guid as the key and TaskItem as the value.
    //
    // Key   = Task ID
    // Value = Complete TaskItem object
    //
    // new() creates an empty dictionary.
    // readonly means the dictionary reference cannot be reassigned.
    // Its contents can still be modified.
    private readonly Dictionary<Guid, TaskItem> _tasks = new();

    // Creates a Lock object for synchronizing access to the dictionary.
    // It ensures that multiple threads do not modify or read the dictionary
    // simultaneously when protected by this lock.
    private readonly Lock _lock = new();

    // Stores the configuration monitor.
    // It allows this service to read TaskSettings.
    // It can also provide updated configuration values when configuration reloads.
    private readonly IOptionsMonitor<TaskSettings> _settings;


    // Constructor.
    // ASP.NET Core Dependency Injection automatically provides
    // an IOptionsMonitor<TaskSettings> instance.
    public InMemoryTaskStore(IOptionsMonitor<TaskSettings> settings)
    {
        // Saves the injected settings object in the private field.
        _settings = settings;

        // Adds some initial example tasks when the service is created.
        SeedInitialTasks();
    }


    // Returns all tasks as an IReadOnlyList.
    // IReadOnlyList means callers cannot modify the returned collection through this interface.
    public IReadOnlyList<TaskItem> GetAll()
    {
        // Acquires the lock before accessing the shared dictionary.
        // Other code using the same lock must wait until this block finishes.
        lock (_lock)
        {
            // Gets all task objects from the dictionary.
            // Orders them by their creation date, oldest first.
            // ToArray() creates a separate array containing the results.
            return _tasks.Values
                .OrderBy(t => t.CreatedAt)
                .ToArray();
        }
    }


    // Finds a task using its unique Guid ID.
    // ? means the method can return either a TaskItem or null.
    public TaskItem? GetById(Guid id)
    {
        // Protects dictionary access from concurrent operations.
        lock (_lock)
        {
            // Searches the dictionary using the supplied ID.
            // Returns the TaskItem if found, otherwise null.
            return _tasks.GetValueOrDefault(id);
        }
    }


    // A read-only property that returns the total number of tasks.
    public int Count
    {
        get
        {
            // Protects the dictionary while reading its count.
            lock (_lock)
            {
                // Returns the number of entries in the dictionary.
                return _tasks.Count;
            }
        }
    }


    // Creates a new task.
    //
    // Returns a tuple containing:
    // Created = The newly created TaskItem, or null if creation fails.
    // Error   = An error message, or null if creation succeeds.
    public (TaskItem? Created, string? Error) Create(CreateTaskRequest request)
    {
        // Removes whitespace from the beginning and end of the task title.
        // Example: "  Learn C#  " becomes "Learn C#".
        var trimmedTitle = request.Title.Trim();

        // Locks the dictionary because we are checking its capacity
        // and potentially adding a new task.
        lock (_lock)
        {
            // Reads the maximum allowed task count from configuration.
            // CurrentValue gives the latest available configuration value.
            var maxTasks = _settings.CurrentValue.MaxTasks;

            // Checks whether the maximum number of tasks has been reached.
            if (_tasks.Count >= maxTasks)
            {
                // Returns no created task and an error message.
                // No task is added to the dictionary.
                return (null, $"Task limit of {maxTasks} reached. Delete an existing task or increase TaskSettings__MaxTasks.");
            }

            // Creates a new TaskItem object.
            var item = new TaskItem(
                // Generates a unique identifier for this task.
                Id: Guid.NewGuid(),

                // Uses the cleaned-up task title.
                Title: trimmedTitle,

                // If Description is null, empty or whitespace,
                // store null. Otherwise, trim its whitespace.
                Description: string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),

                // Copies the completion status from the request.
                IsCompleted: request.IsCompleted,

                // Stores the current UTC date and time.
                CreatedAt: DateTimeOffset.UtcNow);

            // Adds the new task to the dictionary.
            // The task ID becomes the dictionary key.
            _tasks[item.Id] = item;

            // Returns the newly created task and no error.
            return (item, null);
        }
    }


    // Deletes a task using its ID.
    // Returns true if the task was found and deleted.
    // Returns false if the task did not exist.
    public bool Delete(Guid id)
    {
        // Protects the dictionary during deletion.
        lock (_lock)
        {
            // Removes the task associated with the supplied ID.
            // Dictionary.Remove returns true if an entry was removed.
            return _tasks.Remove(id);
        }
    }


    // Private method used internally to insert example tasks.
    // Other classes cannot call this method directly.
    private void SeedInitialTasks()
    {
        // Gets the current UTC date and time.
        var now = DateTimeOffset.UtcNow;

        // Creates the first example task.
        var first = new TaskItem(
            // Uses a predefined Guid as the task ID.
            Guid.Parse("11111111-1111-1111-1111-111111111111"),

            // Task title.
            "Run TaskManager in Kubernetes",

            // Task description.
            "Verify GET /tasks and GET /health inside a Pod.",

            // Task is not completed.
            false,

            // Sets the creation time to two minutes ago.
            now.AddMinutes(-2));


        // Creates the second example task.
        var second = new TaskItem(
            Guid.Parse("22222222-2222-2222-2222-222222222222"),

            "Test replica load balancing",

            "Refresh /health multiple times to see different Pod hostnames respond.",

            false,

            // Sets creation time to one minute ago.
            now.AddMinutes(-1));


        // Creates the third example task.
        var third = new TaskItem(
            Guid.Parse("33333333-3333-3333-3333-333333333333"),

            // This currently has the same title as the second task.
            "Test replica load balancing",

            // This currently has the same description as the second task.
            "Refresh /health multiple times to see different Pod hostnames respond.",

            false,

            // Sets creation time to one minute ago.
            now.AddMinutes(-1));


        // Adds the first task to the dictionary.
        // Key = first.Id, Value = first TaskItem.
        _tasks[first.Id] = first;

        // Adds the second task.
        _tasks[second.Id] = second;

        // Adds the third task.
        _tasks[third.Id] = third;
    }
}