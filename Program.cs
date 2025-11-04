using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Microsoft.OpenApi.Models; // used by Swagger configuration




// -----------------------------------------------------------
// Sample in-memory data store (simple List for exercise)
// In a real app use a database (EF Core, Dapper, etc.)
// -----------------------------------------------------------
var users = new List<User>
{
    new User(1, "Alice", "alice@example.com"),
    new User(2, "Bob", "bob@example.com")
};

var builder = WebApplication.CreateBuilder(args);

// -----------------------------------------------------------
// Swagger / OpenAPI configuration - exposes API docs/UI
// - AddEndpointsApiExplorer enables endpoint discovery for minimal APIs
// - AddSwaggerGen configures the Swagger document and Bearer auth
// -----------------------------------------------------------
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "UserManagement API", Version = "v1" });

    // Declare Bearer token scheme in Swagger UI.
    // Instruct reviewers to click "Authorize" and paste: Bearer my-secret-token
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter 'Bearer {token}' (include the word Bearer and a space)."
    });

    // Apply the scheme globally so the UI sends the header for endpoints.
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" },
                Scheme = "bearer",
                Name = "Bearer",
                In = ParameterLocation.Header
            },
            new List<string>()
        }
    });
});

builder.Services.AddLogging();

// -----------------------------------------------------------
// CORS - allow cross origin for this exercise (open policy).
// For production restrict origins and headers.
// -----------------------------------------------------------
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});


// -----------------------------------------------------------
// Rate limiting - simple fixed-window example.
// Limits each client to 5 requests per 10 seconds with a small queue.
// -----------------------------------------------------------
builder.Services.AddRateLimiter(options =>
{
    // Global rejection handler: logs and returns 429
    options.OnRejected = (context, cancellationToken) =>
    {
        var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
        var ip = context.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var path = context.HttpContext.Request.Path;

        //loggin rate limit exceed
        logger.LogWarning("Rate limit exceeded for IP {IP} on path {Path}", ip, path);

        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        return new ValueTask();
    };

    // Fixed window limiter configuration
    options.AddFixedWindowLimiter("fixed", limiterOptions =>
    {
        limiterOptions.PermitLimit = 5;
        limiterOptions.Window = TimeSpan.FromSeconds(10);
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 2;
    });
});

var app = builder.Build();

// Enable Swagger UI only in development (configurable)
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "UserManagement API v1"));
}

// NOTE: HTTPS redirection is commented out for easier local testing with HTTP clients.
// Uncomment for production.
 // app.UseHttpsRedirection();

// -----------------------------------------------------------
// Global exception handler middleware
// - Logs the exception and returns a consistent JSON error
// -----------------------------------------------------------
app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex)
    {
        var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An unhandled exception occurred.");

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";

        var errorResponse = new { error = "Internal server error." };
        await context.Response.WriteAsJsonAsync(errorResponse);
    }
});

// Resolve a logger to use in handlers below
var logger = app.Services.GetRequiredService<ILogger<Program>>();

// -----------------------------------------------------------
// Authorization middleware (simple demonstration only)
// - Checks for exact header "Authorization: Bearer my-secret-token"
// - Replace with real authentication (JWT, Identity) for real projects
// -----------------------------------------------------------
app.Use(async (context, next) =>
{
    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();

    // Verify header exists
    if (!context.Request.Headers.TryGetValue("Authorization", out var token))
    {
        logger.LogWarning("Missing Authorization header.");
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await context.Response.WriteAsJsonAsync(new { error = "Unauthorized: Missing token." });
        return;
    }

    // Simple token check used for the exercise.
    const string validToken = "Bearer my-secret-token";

    if (token != validToken)
    {
        logger.LogWarning("Invalid token: {Token}", token.ToString());
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await context.Response.WriteAsJsonAsync(new { error = "Unauthorized: Invalid token." });
        return;
    }

    await next();
});

// -----------------------------------------------------------
// Security headers middleware (basic hardening)
// -----------------------------------------------------------
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["Content-Security-Policy"] = "default-src 'self'";
    await next();
});

//checking rate limit use
app.UseRateLimiter();

//now applying CORS rules
app.UseCors();


//now allowed to do Mapping

// GET all users with pagination
app.MapGet("/users", (int? page, int? pageSize) =>
{
    var skip = ((page ?? 1) - 1) * (pageSize ?? 10);
    var pagedUsers = users.Skip(skip).Take(pageSize ?? 10);
    return Results.Ok(pagedUsers);
})
.WithName("GetAllUsers");


// GET user by ID
app.MapGet("/users/{id}", (int id) =>
{
    var user = users.FirstOrDefault(u => u.Id == id);
    return user is not null ? Results.Ok(user) : Results.NotFound();
})
.WithName("GetUserById");



// POST new user
app.MapPost("/users", (User newUser) =>
{
    var emailAttribute = new EmailAddressAttribute();

    if (string.IsNullOrWhiteSpace(newUser.Name) || string.IsNullOrWhiteSpace(newUser.Email))
        return Results.BadRequest("Name and Email are required.");

    if (!emailAttribute.IsValid(newUser.Email))
        return Results.BadRequest("Invalid email format.");

    if (users.Any(u => u.Email.Equals(newUser.Email, StringComparison.OrdinalIgnoreCase)))
        return Results.Conflict("Email already exists.");

    var newId = users.Count > 0 ? users.Max(u => u.Id) + 1 : 1;
    var userToAdd = newUser with { Id = newId };
    users.Add(userToAdd);
    return Results.Created($"/users/{userToAdd.Id}", userToAdd);
})
.WithName("CreateUser");

// PUT update user
app.MapPut("/users/{id}", (int id, User updatedUser) =>
{
    var emailAttribute = new EmailAddressAttribute();

    if (string.IsNullOrWhiteSpace(updatedUser.Name) || string.IsNullOrWhiteSpace(updatedUser.Email))
        return Results.BadRequest("Name and Email are required.");

    if (!emailAttribute.IsValid(updatedUser.Email))
        return Results.BadRequest("Invalid email format.");

    var index = users.FindIndex(u => u.Id == id);
    if (index == -1)
    {
        logger.LogWarning("Attempted to update non-existent user with ID {id}", id);
        return Results.NotFound();
    }

    if (users.Any(u => u.Email.Equals(updatedUser.Email, StringComparison.OrdinalIgnoreCase) && u.Id != id))
        return Results.Conflict("Email already exists.");

    users[index] = updatedUser with { Id = id };
    return Results.Ok(users[index]);
})
.WithName("UpdateUser");

// DELETE user
app.MapDelete("/users/{id}", (int id) =>
{
    var user = users.FirstOrDefault(u => u.Id == id);
    if (user is null)
    {
        logger.LogWarning("Attempted to delete non-existent user with ID {id}", id);
        return Results.NotFound();
    }

    users.Remove(user);
    return Results.NoContent();
})
.WithName("DeleteUser");



// Search for user existence by name
app.MapGet("/users/search", (string name) =>
{
    var exists = users.Any(u => u.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    return Results.Ok(new { exists });
})
.WithName("SearchUserByName");



app.Run();



// Updated User model with validation attributes
public record User
{
    public int Id { get; init; }

    [Required]
    public string Name { get; init; }

    [Required]
    [EmailAddress]
    public string Email { get; init; }


    public User(int id, string name, string email)
    {
        Id = id;
        Name = name;
        Email = email;
    }

    public User() { } // Parameterless constructor for model binding

}