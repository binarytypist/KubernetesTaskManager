// Imports ASP.NET Core MVC functionality.
// Provides ControllerBase, ActionResult, IActionResult,
// routing attributes and HTTP response helpers.
using Microsoft.AspNetCore.Mvc;

// Imports TaskItem and CreateTaskRequest models.
using TaskManager.Api.Models;

// Imports InMemoryTaskStore service.
using TaskManager.Api.Services;


// Defines the namespace for API controllers.
namespace TaskManager.Api.Controllers;

/// <summary>
/// REST endpoints for managing tasks in memory.
/// </summary>

// [ApiController] tells ASP.NET Core that this is an API controller.
// It enables automatic request binding and validation behavior.
[ApiController]

// Defines the base URL for all endpoints in this controller.
// Every endpoint starts with /tasks.
[Route("tasks")]


// public: Other parts of the application can access this controller.
// sealed: Prevents inheritance.
// (InMemoryTaskStore store): C# primary constructor.
// ASP.NET Core Dependency Injection automatically injects the store.
// ControllerBase provides methods for creating HTTP responses.
public sealed class TasksController(InMemoryTaskStore store) : ControllerBase
{

    // HTTP GET /tasks
    // Retrieves all tasks.
    [HttpGet]

    // ActionResult<IReadOnlyList<TaskItem>> means:
    // The method can return either:
    // 1. A list of TaskItem objects.
    // 2. An HTTP response such as 200 OK.
    //
    // Ok() returns HTTP 200 with the task list as JSON.
    public ActionResult<IReadOnlyList<TaskItem>> GetAll()
        => Ok(store.GetAll());


    // HTTP GET /tasks/{id}
    // {id:guid} means the route parameter must be a valid GUID.
    [HttpGet("{id:guid}")]

    // Receives the task ID from the URL.
    // Example: GET /tasks/11111111-1111-1111-1111-111111111111
    public ActionResult<TaskItem> GetById(Guid id)
    {
        // Asks the store to find a task using its ID.
        // Returns a TaskItem if found, otherwise null.
        var task = store.GetById(id);

        // Conditional operator (? :)
        //
        // If task is not null:
        // Return HTTP 200 OK with the task.
        //
        // Otherwise:
        // Return HTTP 404 Not Found with an error message.
        return task is not null
            ? Ok(task)
            : NotFound(new { error = $"Task '{id}' was not found." });
    }


    // HTTP POST /tasks
    // Creates a new task.
    [HttpPost]

    // Receives the incoming request body.
    // ASP.NET Core automatically converts JSON into CreateTaskRequest.
    public ActionResult<TaskItem> Create(CreateTaskRequest request)
    {
        // Checks whether the title is null, empty or contains only whitespace.
        // Example: "", "   " or null.
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            // Adds a validation error associated with the title field.
            ModelState.AddModelError(
                "title",
                "Title is required and cannot be blank.");

            // Returns HTTP 400 Bad Request with validation details.
            return ValidationProblem(ModelState);
        }


        // Removes leading and trailing whitespace.
        // Checks whether the remaining title exceeds 200 characters.
        if (request.Title.Trim().Length > 200)
        {
            // Adds a validation error for the title field.
            ModelState.AddModelError(
                "title",
                "Title must be 200 characters or fewer.");

            // Returns HTTP 400 Bad Request with validation details.
            return ValidationProblem(ModelState);
        }


        // Calls the Create method in InMemoryTaskStore.
        //
        // The method returns a tuple:
        // Created = newly created TaskItem or null.
        // Error   = error message or null.
        //
        // Deconstruction extracts both tuple values into separate variables.
        var (created, error) = store.Create(request);


        // Checks whether task creation failed.
        if (created is null)
        {
            // Returns an HTTP Problem Details response.
            return Problem(

                // Short description of the problem.
                title: "Task limit reached",

                // Detailed error message from the store.
                detail: error,

                // Returns HTTP 409 Conflict.
                statusCode: StatusCodes.Status409Conflict);
        }


        // Returns HTTP 201 Created.
        //
        // CreatedAtAction:
        // 1. Identifies the GetById action.
        // 2. Supplies the newly created task ID as a route parameter.
        // 3. Includes the created TaskItem in the response body.
        //
        // ASP.NET Core generates a Location header pointing to the new task.
        return CreatedAtAction(
            nameof(GetById),
            new { id = created.Id },
            created);
    }


    // HTTP DELETE /tasks/{id}
    // Deletes a task using its GUID.
    [HttpDelete("{id:guid}")]

    // IActionResult allows the method to return different HTTP responses.
    // It does not need to return a TaskItem.
    public IActionResult Delete(Guid id)
    {
        // Calls the Delete method in InMemoryTaskStore.
        // Returns true if the task was deleted.
        // Returns false if the task was not found.
        return store.Delete(id)

            // If deletion succeeds:
            // Return HTTP 204 No Content.
            ? NoContent()

            // If the task does not exist:
            // Return HTTP 404 Not Found with an error message.
            : NotFound(new { error = $"Task '{id}' was not found." });
    }
}