using Microsoft.AspNetCore.Mvc;

// ==============================================================================
// M4 Lab Session 1: Request Flow & Visibility
// ==============================================================================

// ==============================================================================
// EXERCISE 1 - STARTER CODE (INTENTIONALLY BROKEN - MIDDLEWARE ORDERING PROBLEM)
// ==============================================================================
// Uncomment this section to see the problem: anonymous requests get 200 OK
// instead of 401 because the endpoint is mapped BEFORE authentication/authorization

/*
var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddAuthentication("Training")
    .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, TrainingAuthHandler>("Training", null);
builder.Services.AddAuthorization();

var app = builder.Build();

app.UseRouting();

app.MapGet("/api/assessments/results", () => Results.Ok(new
{
    courseCode = "CS-101",
    studentId = "S-001",
    letterGrade = "A"
}));

app.UseAuthentication();
app.UseAuthorization();

app.Run();
*/

// ==============================================================================
// EXERCISE 1 - FIXED CODE (CORRECT MIDDLEWARE ORDERING)
// ==============================================================================
// This version fixes the middleware ordering so anonymous requests get 401

/*
var builder = WebApplication.CreateBuilder(args);

// Services: add authentication / authorization services
builder.Services.AddAuthentication("Training")
    .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, TrainingAuthHandler>("Training", null);
builder.Services.AddAuthorization();

var app = builder.Build();

// TODO 1: Register routing in the pipeline where it belongs for your app.
app.UseRouting();

// TODO 2: Register authentication and authorization in the pipeline where your template and facilitator expect them for a protected minimal API route.
app.UseAuthentication();
app.UseAuthorization();

// TODO 3: Map GET /api/assessments/results with the same response body as the starter, but require authorization for that route.
app.MapGet("/api/assessments/results", () => Results.Ok(new
{
    courseCode = "CS-101",
    studentId = "S-001",
    letterGrade = "A"
})).RequireAuthorization();

app.Run();
*/

// ==============================================================================
// EXERCISE 1B - FINAL CODE (WITH CUSTOM REQUEST LOGGING MIDDLEWARE)
// ==============================================================================
// This is the complete implementation with:
// - RequestLoggingMiddleware for correlation ID and timing
// - UseExceptionHandler for error handling
// - Correct middleware ordering
// ==============================================================================

var builder = WebApplication.CreateBuilder(args);

// Services: add authentication / authorization services
builder.Services.AddAuthentication("Training")
    .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, TrainingAuthHandler>("Training", null);
builder.Services.AddAuthorization();

builder.Services.AddSingleton<EnrollmentWorker>();
builder.Services.AddScoped<IEnrollmentService, EnrollmentService>();

builder.Services.AddOptions<PaymentOptions>()
    .BindConfiguration("Payments")
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});

var app = builder.Build();

// Register RequestLoggingMiddleware first (outer wrapper)
app.UseMiddleware<RequestLoggingMiddleware>();

// Then UseExceptionHandler
app.UseExceptionHandler("/error");

// Then UseHttpsRedirection
app.UseHttpsRedirection();

// Then UseRouting
app.UseRouting();

// Then UseAuthentication
app.UseAuthentication();

// Then UseAuthorization
app.UseAuthorization();

// Map GET /api/assessments/results last, still with .RequireAuthorization()
app.MapGet("/api/assessments/results", () => Results.Ok(new
{
    courseCode = "CS-101",
    studentId = "S-001",
    letterGrade = "A"
})).RequireAuthorization();

// Exercise 2: Smoke-test route for captive dependency testing
app.MapGet("/api/enrollments/worker-smoke", ([FromServices] EnrollmentWorker worker) =>
{
    worker.ProcessBatch();
    return Results.Ok("processed");
});

app.MapPost("/api/enrollments", async ([FromServices] IEnrollmentService service, string studentId, string courseCode) =>
{
    var result = await service.EnrollAsync(studentId, courseCode);
    return Results.Ok(result);
});

app.MapGet("/api/enrollments/{id}", async ([FromServices] IEnrollmentService service, string id) =>
{
    var result = await service.GetByIdAsync(id);
    return result is not null ? Results.Ok(result) : Results.NotFound();
});

app.MapDelete("/api/enrollments/{id}", async ([FromServices] IEnrollmentService service, string id) =>
{
    var removed = await service.DeleteAsync(id);
    return removed ? Results.NoContent() : Results.NotFound();
});

app.Run();
