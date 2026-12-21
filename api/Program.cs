using JobMatch.Api.AiService;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

// Built-in health checks. Right now it only says "the process is up".
// In Phase 3 we add a PostgreSQL check here, so /health also proves the DB is reachable.
builder.Services.AddHealthChecks();

// If the address is missing, stop at startup instead of failing on the first upload.
var aiServiceUrl = builder.Configuration["AiService:BaseUrl"]
    ?? throw new InvalidOperationException("The setting AiService:BaseUrl is missing.");

// Typed client: every AiServiceClient gets an HttpClient that already has these settings.
builder.Services.AddHttpClient<AiServiceClient>(client =>
{
    client.BaseAddress = new Uri(aiServiceUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Returns 200 "Healthy" when every registered check passes, 503 "Unhealthy" otherwise.
app.MapHealthChecks("/health");

app.Run();
