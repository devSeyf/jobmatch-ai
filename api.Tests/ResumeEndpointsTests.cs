using System.Net;
using System.Net.Http.Json;
using System.Text;
using JobMatch.Api.AiService;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace JobMatch.Api.Tests;

/// <summary>Starts the real API in memory. Only the Python service is fake.</summary>
public class ResumeEndpointsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Returns_the_text_of_the_resume()
    {
        var response = await Upload(HttpStatusCode.OK, """{"text":"Azure project","pages":2}""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new ParsedResume("Azure project", 2), await response.Content.ReadFromJsonAsync<ParsedResume>());
    }

    [Fact]
    public async Task Returns_422_with_the_reason_for_a_bad_file()
    {
        var response = await Upload(
            HttpStatusCode.UnprocessableEntity, """{"detail":"The file is not a valid PDF."}""");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("The file is not a valid PDF.", problem!.Detail);
    }

    [Fact]
    public async Task Returns_503_without_internal_details_when_python_fails()
    {
        var response = await Upload(HttpStatusCode.InternalServerError, "secret stack trace");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.DoesNotContain("secret", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Returns_400_when_no_file_is_sent()
    {
        using var form = new MultipartFormDataContent { { new StringContent("hello"), "note" } };

        var response = await factory.CreateClient().PostAsync("/resumes", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<HttpResponseMessage> Upload(HttpStatusCode pythonStatus, string pythonBody)
    {
        var api = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddHttpClient<AiServiceClient>()
                .ConfigurePrimaryHttpMessageHandler(() => new FakePythonService(pythonStatus, pythonBody))));

        using var form = new MultipartFormDataContent
        {
            { new ByteArrayContent("fake pdf"u8.ToArray()), "file", "my-cv.pdf" },
        };
        return await api.CreateClient().PostAsync("/resumes", form);
    }

    private class FakePythonService(HttpStatusCode status, string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            });
    }
}
