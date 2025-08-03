using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Rewrite;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseRewriter(new RewriteOptions().AddRedirect("task/(.*)", "todos/$1"));

app.Use(async (context, next) =>
{
    Console.WriteLine($"[{context.Request} {context.Request.Method} {context.Request.Path} {DateTime.UtcNow}] Started.");
    await next(context);
    Console.WriteLine($"[{context.Request} {context.Request.Method} {context.Request.Path} {DateTime.UtcNow}] Finished.");
});

var todos = new List<Todo>();

app.MapGet("/todos", () => todos);

app.MapGet("/todos/{id}", Results<Ok<Todo>, NotFound> (int id) =>
{
    var targetTodo = todos.SingleOrDefault(x => x.Id == id);

    return targetTodo is null
        ? TypedResults.NotFound()
        : TypedResults.Ok(targetTodo);
})
.AddEndpointFilter(async (context, next) =>
{
    var taskId = context.GetArgument<int>(0);
    var errors = new Dictionary<string, string[]>();

    if (taskId <= 0)
        return Results.Problem("Invalid Id Passed.");

    var found = todos.Where(x => x.Id == taskId);

    if (found.Count() <= 0)
        return Results.Problem("No records found.");

    return await next(context);
});

app.MapPost("/todos", (Todo task) =>
{
    todos.Add(task);
    return TypedResults.Created("/todos/{id}", task);
})
.AddEndpointFilter(async (context, next) =>
{
    var taskArgument = context.GetArgument<Todo>(0);
    var errors = new Dictionary<string, string[]>();

    if (taskArgument.DueDate < DateTime.UtcNow)
        errors.Add(nameof(Todo.DueDate), ["Cannot have duedate in the past."]);
    if (taskArgument.IsCompleted)
        errors.Add(nameof(Todo.IsCompleted), ["Cannot add completed task."]);

    if (errors.Count > 0)
        return Results.ValidationProblem(errors);

    return await next(context);
});

app.MapDelete("/todos/{id}", (int id) =>
{
    todos.RemoveAll(x => x.Id == id);
    return TypedResults.NoContent();
})
.AddEndpointFilter(async (context, next) =>
{
    var taskId = context.GetArgument<int>(0);
    var errors = new Dictionary<string, string[]>();

    if (taskId <= 0)
        return Results.Problem("Invalid Id Passed.");

    var found = todos.Where(x => x.Id == taskId);

    if (found.Count() <= 0)
        return Results.Problem("No records found.");

    return await next(context);
});

app.Run();


public record Todo(int Id, string Name, DateTime DueDate, bool IsCompleted);