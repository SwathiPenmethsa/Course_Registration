using CourseRegistration.Api.Enrollment;

namespace CourseRegistration.Api;

public static class CourseRegistrationEndpoints
{
    public static WebApplication MapCourseRegistrationEndpoints(this WebApplication app)
    {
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

        return app;
    }

    private static IResult ToHttpResult(EnrollmentResult result) => result.Status switch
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
}
