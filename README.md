# Course Registration API

A small ASP.NET Core Minimal API for one course offering, targeting .NET 8. Enrollment state is held in memory and resets when the process restarts.

## Assumptions and policy

- The single offering's capacity and required prerequisite course IDs are configured in `appsettings.json` (default capacity: 2; prerequisite: `COURSE-101`).
- `learnerId` is the learner identity for this prototype. IDs are trimmed and compared case-insensitively.
- A learner must provide every configured prerequisite in `completedPrerequisites` before enrollment or waitlisting. Ineligible requests are rejected and are **not added** to the waitlist.
- Waitlist order is FIFO among eligible requests. Eligibility is checked again on promotion; any stale ineligible entry is retained but skipped, and the next eligible entry is promoted. Prerequisite records are captured when the learner joins the waitlist and are immutable in this in-memory slice.
- Duplicate requests for an enrolled or waitlisted learner are rejected without changing state. A drop only succeeds for an enrolled learner; dropping a waitlisted or unknown learner returns a conflict and leaves state unchanged.
- All service operations are guarded by one in-process lock. This prevents races within one API process, but is not shared across multiple replicas and is not durable.

## Endpoints

- `GET /api/course-offering` — capacity, prerequisites, enrolled IDs, waitlist, and open seats.
- `POST /api/course-offering/enroll` — JSON: `{ "learnerId": "ada", "completedPrerequisites": ["COURSE-101"] }`.
- `POST /api/course-offering/drop` — JSON: `{ "learnerId": "ada" }`; opens a seat and promotes the earliest eligible waitlisted learner atomically.
- `GET /health` — health check.

Swagger UI is available at `/swagger` in Development. Invalid input returns HTTP 400, unmet prerequisites 422, duplicate/not-enrolled conflicts 409, and successful operations 200.

## Run locally

Requires the .NET 8 SDK. From the repository root:

```bash
dotnet run --project src/CourseRegistration.Api
```

The HTTP launch profile serves at `http://localhost:5080`; open `http://localhost:5080/swagger`.

To change offering settings, edit `CourseOffering:Capacity` and `CourseOffering:RequiredPrerequisites` in `src/CourseRegistration.Api/appsettings.json`.

## Tests

```bash
dotnet test tests/CourseRegistration.Api.Tests/CourseRegistration.Api.Tests.csproj
```

Focused tests cover available/full capacity, duplicate enrollment and waitlisting, FIFO promotion, prerequisite rejection, invalid/repeated drops, and concurrent enrollment.

## Design notes and limitations

The API delegates state changes to `IEnrollmentService`; `InMemoryEnrollmentService` owns the enrollment invariant (`enrolled <= capacity`), deduplication, FIFO order, and atomic drop-plus-promotion. A small global lock is intentionally used for this single-offering prototype; a persistent multi-instance system would need transactional storage and a durable ordering key. There is no catalog, identity provider, database, or external prerequisite validation. The prerequisite IDs in request JSON are caller-supplied for the prototype and must not be trusted as proof in a real registration system.

## AI use record

This feature was created with AI assistance. The engineering prompt was: “Implement enrollment, dropping, and FIFO waitlist promotion for one course offering; a learner may enroll only once; enforce prerequisites, define and consistently apply an ineligible-waitlist policy, cover acceptance criteria with focused automated tests, and include design/setup/AI-use documentation.” The AI response summary was to use a bounded Minimal API, a service boundary, a synchronized in-memory store, explicit prerequisite and waitlist rules, and tests for success, duplicate, promotion, invalid-input, and concurrency cases. The service boundary, API contract, rule definitions, implementation, and test cases were applied and documented in this commit. Verification commands are `dotnet test tests/CourseRegistration.Api.Tests/CourseRegistration.Api.Tests.csproj` and `dotnet run --project src/CourseRegistration.Api`; these commands have **not been run in this environment**, so test/build success is not claimed.
