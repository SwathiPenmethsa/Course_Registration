namespace CourseRegistration.Api.Enrollment;

public enum EnrollmentStatus
{
    Enrolled,
    Waitlisted,
    Dropped,
    AlreadyRegistered,
    PrerequisiteNotMet,
    InvalidRequest,
    NotEnrolled
}

public sealed record EnrollmentResult(
    EnrollmentStatus Status,
    string Message,
    string? LearnerId = null,
    string? PromotedLearnerId = null);

public sealed record CourseOfferingStatus(
    int Capacity,
    IReadOnlyList<string> RequiredPrerequisites,
    IReadOnlyList<string> EnrolledLearners,
    IReadOnlyList<string> WaitlistedLearners,
    int AvailableSeats);

public interface IEnrollmentService
{
    EnrollmentResult Enroll(string? learnerId, IEnumerable<string>? completedPrerequisites);
    EnrollmentResult Drop(string? learnerId);
    CourseOfferingStatus GetStatus();
}
