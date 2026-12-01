using CourseRegistration.Api.Enrollment;

namespace CourseRegistration.Api.Tests;

public sealed class InMemoryEnrollmentServiceTests
{
    private static readonly string[] Prerequisites = ["COURSE-101"];

    [Fact]
    public void EnrollsWhenCapacityIsAvailable()
    {
        var service = CreateService(capacity: 2);

        var result = service.Enroll("Juana", Prerequisites);

        Assert.Equal(EnrollmentStatus.Enrolled, result.Status);
        Assert.Equal(["Juana"], service.GetStatus().EnrolledLearners);
        Assert.Equal(1, service.GetStatus().AvailableSeats);
    }

    [Fact]
    public void AddsEligibleLearnerToWaitlistWhenCourseIsFull()
    {
        var service = CreateService(capacity: 1);
        service.Enroll("Juana", Prerequisites);

        var result = service.Enroll("Raj", Prerequisites);

        Assert.Equal(EnrollmentStatus.Waitlisted, result.Status);
        Assert.Equal(["Raj"], service.GetStatus().WaitlistedLearners);
    }

    [Fact]
    public void DuplicateEnrollmentDoesNotCreateAnotherRecord()
    {
        var service = CreateService(capacity: 1);
        service.Enroll("Juana", Prerequisites);

        var result = service.Enroll("Juana", Prerequisites);
        var status = service.GetStatus();

        Assert.Equal(EnrollmentStatus.AlreadyRegistered, result.Status);
        Assert.Single(status.EnrolledLearners);
        Assert.Empty(status.WaitlistedLearners);
    }

    [Fact]
    public void DuplicateWaitlistRequestDoesNotCreateAnotherEntry()
    {
        var service = CreateService(capacity: 1);
        service.Enroll("Juana", Prerequisites);
        service.Enroll("Raj", Prerequisites);

        var result = service.Enroll("Raj", Prerequisites);

        Assert.Equal(EnrollmentStatus.AlreadyRegistered, result.Status);
        Assert.Equal(["Raj"], service.GetStatus().WaitlistedLearners);
    }

    [Fact]
    public void DropPromotesEarliestWaitlistedLearner()
    {
        var service = CreateService(capacity: 1);
        service.Enroll("Juana", Prerequisites);
        service.Enroll("Raj", Prerequisites);
        service.Enroll("Leela", Prerequisites);

        var result = service.Drop("Juana");
        var status = service.GetStatus();

        Assert.Equal(EnrollmentStatus.Dropped, result.Status);
        Assert.Equal("Raj", result.PromotedLearnerId);
        Assert.Equal(["Raj"], status.EnrolledLearners);
        Assert.Equal(["Leela"], status.WaitlistedLearners);
        Assert.Equal(0, status.AvailableSeats);
    }

    [Fact]
    public void PrerequisiteFailureDoesNotEnrollOrWaitlistLearner()
    {
        var service = CreateService(capacity: 1);

        var result = service.Enroll("Juana", completedPrerequisites: []);

        Assert.Equal(EnrollmentStatus.PrerequisiteNotMet, result.Status);
        Assert.Empty(service.GetStatus().EnrolledLearners);
        Assert.Empty(service.GetStatus().WaitlistedLearners);
    }

    [Fact]
    public void InvalidAndRepeatedDropsDoNotChangeState()
    {
        var service = CreateService(capacity: 1);
        service.Enroll("Juana", Prerequisites);
        service.Enroll("Raj", Prerequisites);

        var blankDrop = service.Drop(" ");
        var firstDrop = service.Drop("Juana");
        var repeatedDrop = service.Drop("Juana");
        var status = service.GetStatus();

        Assert.Equal(EnrollmentStatus.InvalidRequest, blankDrop.Status);
        Assert.Equal(EnrollmentStatus.Dropped, firstDrop.Status);
        Assert.Equal(EnrollmentStatus.NotEnrolled, repeatedDrop.Status);
        Assert.Equal(["Raj"], status.EnrolledLearners);
        Assert.Empty(status.WaitlistedLearners);
        Assert.Equal(0, status.AvailableSeats);
    }

    [Fact]
    public async Task ConcurrentEnrollmentsNeverExceedCapacityOrDuplicateLearners()
    {
        const int capacity = 3;
        var service = CreateService(capacity);
        var tasks = Enumerable.Range(0, 40)
            .Select(index => Task.Run(() => service.Enroll($"learner-{index}", Prerequisites)));

        await Task.WhenAll(tasks);
        var status = service.GetStatus();

        Assert.Equal(capacity, status.EnrolledLearners.Count);
        Assert.Equal(37, status.WaitlistedLearners.Count);
        Assert.Equal(40, status.EnrolledLearners.Concat(status.WaitlistedLearners).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    private static InMemoryEnrollmentService CreateService(int capacity) =>
        new(capacity, Prerequisites);
}
