# Course Registration API

A starter ASP.NET Core Minimal API for the CourseWaitlist assessment, targeting .NET 8.

## Requirements

- .NET 8 SDK

## Run locally

From the repository root:

```bash
dotnet run --project src/CourseRegistration.Api
```

In Development, Swagger UI is available at <http://localhost:5080/swagger>. The HTTPS launch profile uses <https://localhost:7080/swagger>.

## Endpoints

- `GET /health` — returns the service health status.
- `GET /api/courses` — starter endpoint that currently returns an empty list.
