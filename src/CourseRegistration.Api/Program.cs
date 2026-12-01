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
app.MapCourseRegistrationEndpoints();

app.Run();
