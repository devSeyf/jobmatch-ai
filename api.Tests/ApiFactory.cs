using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace JobMatch.Api.Tests;

/// <summary>Starts the real API in memory with a fake key, so a test can never spend money.</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("Llm:ApiKey", "test-key");
}
