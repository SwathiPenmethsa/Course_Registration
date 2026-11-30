var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapGet("/health", () => Results.Ok(new { status = "healthy" }))
    .WithName("GetHealth")
    .WithTags("Health")
    .WithOpenApi();

app.MapGet("/api/courses", () => Results.Ok(Array.Empty<Course>()))
    .WithName("GetCourses")
    .WithTags("Courses")
    .WithOpenApi();

app.Run();

internal sealed record Course(int Id, string Name);
