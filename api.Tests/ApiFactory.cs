using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace JobMatch.Api.Tests;

/// <summary>Starts the real API in memory with a fake key, so a test can never spend money.</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    /// <summary>A client for an API whose language model is <paramref name="provider"/>.</summary>
    public HttpClient CreateClient(FakeProvider provider) =>
        WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<IChatCompletionService>(
                new OpenAIChatCompletionService("gpt-test", "test-key", httpClient: new HttpClient(provider)))))
        .CreateClient();

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("Llm:ApiKey", "test-key");
}
