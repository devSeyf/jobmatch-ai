var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

// Built-in health checks. Right now it only says "the process is up".
// In Phase 3 we add a PostgreSQL check here, so /health also proves the DB is reachable.
builder.Services.AddHealthChecks();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Returns 200 "Healthy" when every registered check passes, 503 "Unhealthy" otherwise.
app.MapHealthChecks("/health");

app.Run();
