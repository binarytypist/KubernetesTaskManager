using Microsoft.AspNetCore.Mvc;
using TaskManager.Api.Models;
using TaskManager.Api.Services;

namespace TaskManager.Api.Controllers;

/// <summary>
/// REST endpoints for managing tasks in memory.
/// </summary>
[ApiController]
[Route("tasks")]
public sealed class TasksController(InMemoryTaskStore store) : ControllerBase
{
    [HttpGet]
    public ActionResult<IReadOnlyList<TaskItem>> GetAll() => Ok(store.GetAll());

    [HttpGet("{id:guid}")]
    public ActionResult<TaskItem> GetById(Guid id)
    {
        var task = store.GetById(id);
        return task is not null
            ? Ok(task)
            : NotFound(new { error = $"Task '{id}' was not found." });
    }

    [HttpPost]
    public ActionResult<TaskItem> Create(CreateTaskRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            ModelState.AddModelError("title", "Title is required and cannot be blank.");
            return ValidationProblem(ModelState);
        }

        if (request.Title.Trim().Length > 200)
        {
            ModelState.AddModelError("title", "Title must be 200 characters or fewer.");
            return ValidationProblem(ModelState);
        }

        var (created, error) = store.Create(request);
        if (created is null)
        {
            return Problem(
                title: "Task limit reached",
                detail: error,
                statusCode: StatusCodes.Status409Conflict);
        }

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpDelete("{id:guid}")]
    public IActionResult Delete(Guid id)
    {
        return store.Delete(id)
            ? NoContent()
            : NotFound(new { error = $"Task '{id}' was not found." });
    }
}
