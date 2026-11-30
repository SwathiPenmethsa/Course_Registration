namespace CourseRegistration.Api.Enrollment;

/// <summary>
/// Thread-safe, in-memory implementation for the single configured course offering.
/// The lock makes each enroll/drop/promotion operation atomic within this process.
/// </summary>
public sealed class InMemoryEnrollmentService : IEnrollmentService
{
    private readonly object _gate = new();
    private readonly int _capacity;
    private readonly HashSet<string> _requiredPrerequisites;
    private readonly List<string> _enrolled = [];
    private readonly List<WaitlistEntry> _waitlist = [];
    private long _nextWaitlistOrder;

    public InMemoryEnrollmentService(int capacity, IEnumerable<string> requiredPrerequisites)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be greater than zero.");
        }

        ArgumentNullException.ThrowIfNull(requiredPrerequisites);
        _capacity = capacity;
        _requiredPrerequisites = new HashSet<string>(requiredPrerequisites, StringComparer.OrdinalIgnoreCase);
    }

    public EnrollmentResult Enroll(string? learnerId, IEnumerable<string>? completedPrerequisites)
    {
        if (string.IsNullOrWhiteSpace(learnerId))
        {
            return new(EnrollmentStatus.InvalidRequest, "LearnerId is required.");
        }

        var normalizedId = learnerId.Trim();
        var completed = new HashSet<string>(completedPrerequisites ?? [], StringComparer.OrdinalIgnoreCase);

        lock (_gate)
        {
            if (_enrolled.Contains(normalizedId, StringComparer.OrdinalIgnoreCase) ||
                _waitlist.Any(entry => IdEquals(entry.LearnerId, normalizedId)))
            {
                return new(EnrollmentStatus.AlreadyRegistered, "Learner is already enrolled or waitlisted.", normalizedId);
            }

            if (!IsEligible(completed))
            {
                return new(EnrollmentStatus.PrerequisiteNotMet, "Learner has not completed all required prerequisites.", normalizedId);
            }

            if (_enrolled.Count < _capacity)
            {
                _enrolled.Add(normalizedId);
                return new(EnrollmentStatus.Enrolled, "Learner enrolled successfully.", normalizedId);
            }

            _waitlist.Add(new WaitlistEntry(normalizedId, completed, _nextWaitlistOrder++));
            return new(EnrollmentStatus.Waitlisted, "Course is full; learner added to the waitlist.", normalizedId);
        }
    }

    public EnrollmentResult Drop(string? learnerId)
    {
        if (string.IsNullOrWhiteSpace(learnerId))
        {
            return new(EnrollmentStatus.InvalidRequest, "LearnerId is required.");
        }

        var normalizedId = learnerId.Trim();

        lock (_gate)
        {
            var enrolledIndex = _enrolled.FindIndex(id => IdEquals(id, normalizedId));
            if (enrolledIndex < 0)
            {
                return new(EnrollmentStatus.NotEnrolled, "Learner is not currently enrolled; no state was changed.", normalizedId);
            }

            _enrolled.RemoveAt(enrolledIndex);
            var promoted = PromoteEarliestEligible();
            return new(EnrollmentStatus.Dropped, promoted is null
                ? "Learner dropped; no eligible learner was available for promotion."
                : $"Learner dropped; {promoted} was promoted from the waitlist.", normalizedId, promoted);
        }
    }

    public CourseOfferingStatus GetStatus()
    {
        lock (_gate)
        {
            return new CourseOfferingStatus(
                _capacity,
                _requiredPrerequisites.Order(StringComparer.OrdinalIgnoreCase).ToArray(),
                _enrolled.ToArray(),
                _waitlist.OrderBy(entry => entry.Order).Select(entry => entry.LearnerId).ToArray(),
                _capacity - _enrolled.Count);
        }
    }

    private string? PromoteEarliestEligible()
    {
        // Defensive policy: retain but skip any waitlist entry that is no longer eligible.
        // Continue in FIFO order until the first eligible learner is found.
        foreach (var entry in _waitlist.OrderBy(entry => entry.Order).ToArray())
        {
            if (!IsEligible(entry.CompletedPrerequisites))
            {
                continue;
            }

            _waitlist.Remove(entry);
            _enrolled.Add(entry.LearnerId);
            return entry.LearnerId;
        }

        return null;
    }

    private bool IsEligible(HashSet<string> completedPrerequisites) =>
        _requiredPrerequisites.IsSubsetOf(completedPrerequisites);

    private static bool IdEquals(string left, string right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    private sealed record WaitlistEntry(string LearnerId, HashSet<string> CompletedPrerequisites, long Order);
}
