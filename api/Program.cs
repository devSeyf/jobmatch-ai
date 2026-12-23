using System.ClientModel;
using JobMatch.Api.AiService;
using JobMatch.Api.Jobs;
using JobMatch.Api.Llm;
using JobMatch.Api.Resumes;
using Microsoft.SemanticKernel;
using OpenAI;
using Scalar.AspNetCore;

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

// The key is a secret, so it comes from an environment variable and is never in a file we commit.
// Docker Compose passes an empty value when .env has no key, so we check for empty too.
var llmKey = builder.Configuration["Llm:ApiKey"];
if (string.IsNullOrWhiteSpace(llmKey))
{
    throw new InvalidOperationException("The setting Llm:ApiKey is missing. Set LLM_API_KEY in .env.");
}

var llmUrl = builder.Configuration["Llm:BaseUrl"]
    ?? throw new InvalidOperationException("The setting Llm:BaseUrl is missing.");
var chatModel = builder.Configuration["Llm:ChatModel"]
    ?? throw new InvalidOperationException("The setting Llm:ChatModel is missing.");

// Semantic Kernel: registers IChatCompletionService, the interface the rest of our code uses.
// Gemini accepts the same requests as OpenAI, so we use the OpenAI connector with Gemini's address.
var llmClient = new OpenAIClient(
    new ApiKeyCredential(llmKey), new OpenAIClientOptions { Endpoint = new Uri(llmUrl) });
builder.Services.AddOpenAIChatCompletion(chatModel, llmClient);
builder.Services.AddSingleton<StructuredExtractor>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Test page at /scalar, built from the OpenAPI file above.
    // Its adverts and online extras are off.
    app.MapScalarApiReference(options => options
        .HideDeveloperTools()
        .DisableTelemetry()
        .DisableAgent()
        .DisableDefaultFonts());
}

// Returns 200 "Healthy" when every registered check passes, 503 "Unhealthy" otherwise.
app.MapHealthChecks("/health");

app.MapResumeEndpoints();
app.MapJobEndpoints();

app.Run();
