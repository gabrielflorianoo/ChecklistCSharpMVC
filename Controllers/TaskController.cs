using System.Security.Claims;
using ChecklistCSharp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChecklistCSharp.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class TaskController : ControllerBase
    {
        private static List<TodoItem> _tasks =
        [
            new TodoItem
            {
                Id = 1,
                UserId = 1,
                Title = "Sample TodoItem",
                Description = "This is a sample task",
                IsCompleted = false,
                DueDate = DateTime.Now.AddDays(1),
            },
        ];
        private static int _nextId = 2;

        private int GetUserId()
        {
            var userId = int.Parse(
                User.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value
            );

            if (
                !int.TryParse(
                    User.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value,
                    out var uid
                )
            )
            {
                throw new UnauthorizedAccessException();
            }

            return userId;
        }

        [HttpGet]
        public ActionResult<IEnumerable<TodoItem>> GetAll(
            bool? isCompleted = null,
            string? dueDate = null,
            string? titleContains = null,
            int? pageSize = null,
            int? pageNumber = null
        )
        {
            var userId = GetUserId();

            var query = _tasks.AsQueryable().Where(t => t.UserId == userId);
            if (isCompleted.HasValue)
            {
                query = query.Where(t => t.IsCompleted == isCompleted.Value);
            }
            if (!string.IsNullOrEmpty(dueDate))
            {
                if (DateTime.TryParse(dueDate, out var parsedDueDate))
                {
                    query = query.Where(t =>
                        t.DueDate.HasValue && t.DueDate.Value.Date >= parsedDueDate.Date
                    );
                }
            }
            if (!string.IsNullOrEmpty(titleContains))
            {
                query = query.Where(t =>
                    t.Title.Contains(titleContains, StringComparison.OrdinalIgnoreCase)
                );
            }
            if (pageSize.HasValue && pageNumber.HasValue && pageSize > 0 && pageNumber > 0)
            {
                query = query.Skip((pageNumber.Value - 1) * pageSize.Value).Take(pageSize.Value);
            }
            var userTasks = query.ToList();

            return Ok(userTasks);
        }

        [HttpGet("{id}")]
        public ActionResult<TodoItem> GetById(int id)
        {
            var userId = GetUserId();

            var task = _tasks.FirstOrDefault(t => t.Id == id && t.UserId == userId);
            if (task == null)
            {
                return NotFound();
            }
            return Ok(task);
        }

        [HttpPost]
        public ActionResult<TodoItem> Create(TodoItem task)
        {
            var userId = GetUserId();

            task.UserId = userId;
            task.Id = _nextId++;
            task.CreatedAt = DateTime.Now;
            _tasks.Add(task);
            return CreatedAtAction(nameof(GetById), new { id = task.Id }, task);
        }

        [HttpPut("{id}")]
        public IActionResult Update(int id, TodoItem updatedTask)
        {
            var userId = GetUserId();

            var task = _tasks.FirstOrDefault(t => t.Id == id && t.UserId == userId);
            if (task == null)
            {
                return NotFound();
            }
            task.Title = updatedTask.Title;
            task.Description = updatedTask.Description;
            task.IsCompleted = updatedTask.IsCompleted;
            task.DueDate = updatedTask.DueDate;
            return NoContent();
        }

        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            var userId = GetUserId();

            var task = _tasks.FirstOrDefault(t => t.Id == id && t.UserId == userId);
            if (task == null)
            {
                return NotFound();
            }
            _tasks.Remove(task);
            return NoContent();
        }

        [HttpGet("completed")]
        public ActionResult<IEnumerable<TodoItem>> GetCompleted()
        {
            var userId = GetUserId();

            var completedTasks = _tasks.Where(t => t.IsCompleted && t.UserId == userId).ToList();
            return Ok(completedTasks);
        }
    }
}
