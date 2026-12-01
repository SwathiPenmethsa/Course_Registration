using CourseRegistration.Api.Enrollment;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var courseOfferingSection = builder.Configuration.GetRequiredSection("CourseOffering");
var capacity = courseOfferingSection.GetValue<int>("Capacity");
var requiredPrerequisites = courseOfferingSection
    .GetSection("RequiredPrerequisites")
    .Get<string[]>();

if (capacity <= 0)
{
    throw new InvalidOperationException("CourseOffering:Capacity must be greater than zero.");
}

if (requiredPrerequisites is null || requiredPrerequisites.Length == 0)
{
    throw new InvalidOperationException("CourseOffering:RequiredPrerequisites must contain at least one prerequisite.");
}

builder.Services.AddSingleton<IEnrollmentService>(_ => new InMemoryEnrollmentService(
    capacity,
    requiredPrerequisites));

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

app.MapGet("/api/course-offering", (IEnrollmentService service) =>
        Results.Ok(service.GetStatus()))
    .WithName("GetCourseOffering")
    .WithTags("Enrollment")
    .WithOpenApi();

app.MapPost("/api/course-offering/enroll", (EnrollmentRequest request, IEnrollmentService service) =>
        ToHttpResult(service.Enroll(request.LearnerId, request.CompletedPrerequisites)))
    .WithName("EnrollLearner")
    .WithTags("Enrollment")
    .WithOpenApi();

app.MapPost("/api/course-offering/drop", (DropRequest request, IEnrollmentService service) =>
        ToHttpResult(service.Drop(request.LearnerId)))
    .WithName("DropLearner")
    .WithTags("Enrollment")
    .WithOpenApi();

app.Run();

static IResult ToHttpResult(EnrollmentResult result) => result.Status switch
{
    EnrollmentStatus.Enrolled or EnrollmentStatus.Waitlisted or EnrollmentStatus.Dropped =>
        Results.Ok(result),
    EnrollmentStatus.InvalidRequest => Results.BadRequest(result),
    EnrollmentStatus.PrerequisiteNotMet => Results.UnprocessableEntity(result),
    EnrollmentStatus.AlreadyRegistered or EnrollmentStatus.NotEnrolled =>
        Results.Conflict(result),
    _ => Results.Problem("Unexpected enrollment result.")
};

public sealed record EnrollmentRequest(string? LearnerId, string[]? CompletedPrerequisites);
public sealed record DropRequest(string? LearnerId);
