using System.Net;
using System.Text;
using JobMatch.Api.AiService;

namespace JobMatch.Api.Tests;

public class AiServiceClientTests
{
    [Fact]
    public async Task Sends_the_pdf_and_returns_the_parsed_text()
    {
        string? path = null, contentType = null, body = null;
        var client = CreateClient(async request =>
        {
            path = request.RequestUri!.AbsolutePath;
            contentType = request.Content!.Headers.ContentType!.MediaType;
            body = await request.Content.ReadAsStringAsync();
            return Json(HttpStatusCode.OK, """{"text":"Azure project","pages":2}""");
        });

        var result = await Parse(client);

        Assert.Equal(new ParsedResume("Azure project", 2), result);
        Assert.Equal("/parse", path);
        Assert.Equal("multipart/form-data", contentType);
        Assert.Contains("name=file", body);
        Assert.Contains("fake pdf", body);
    }

    [Fact]
    public async Task Passes_on_the_reason_when_the_file_is_rejected()
    {
        var client = CreateClient(HttpStatusCode.UnprocessableEntity, """{"detail":"The file is not a valid PDF."}""");

        var error = await Assert.ThrowsAsync<ResumeRejectedException>(() => Parse(client));

        Assert.Equal("The file is not a valid PDF.", error.Message);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "Internal Server Error")]
    [InlineData(HttpStatusCode.OK, "not json")]
    [InlineData(HttpStatusCode.OK, "null")]
    // FastAPI's own validation errors have a list in "detail". That is our bug, not the user's.
    [InlineData(HttpStatusCode.UnprocessableEntity, """{"detail":[{"msg":"Field required"}]}""")]
    public async Task Reports_a_service_failure_for_an_unexpected_answer(HttpStatusCode status, string body)
    {
        await Assert.ThrowsAsync<AiServiceException>(() => Parse(CreateClient(status, body)));
    }

    [Fact]
    public async Task Reports_a_service_failure_when_python_is_not_running()
    {
        var client = CreateClient(_ => throw new HttpRequestException("Connection refused"));

        await Assert.ThrowsAsync<AiServiceException>(() => Parse(client));
    }

    [Fact]
    public async Task Reports_a_service_failure_on_timeout()
    {
        var client = CreateClient(NeverAnswers, timeout: TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAsync<AiServiceException>(() => Parse(client));
    }

    [Fact]
    public async Task Is_not_a_service_failure_when_the_user_cancels()
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Parse(CreateClient(NeverAnswers), cancellation.Token));
    }

    private static Task<ParsedResume> Parse(AiServiceClient client, CancellationToken cancellationToken = default) =>
        client.ParseResumeAsync(new MemoryStream("fake pdf"u8.ToArray()), cancellationToken);

    private static AiServiceClient CreateClient(HttpStatusCode status, string body) =>
        CreateClient(_ => Task.FromResult(Json(status, body)));

    private static AiServiceClient CreateClient(
        Func<HttpRequestMessage, Task<HttpResponseMessage>> answer, TimeSpan? timeout = null) =>
        CreateClient((request, _) => answer(request), timeout);

    private static AiServiceClient CreateClient(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> answer, TimeSpan? timeout = null) =>
        new(new HttpClient(new FakePythonService(answer))
        {
            BaseAddress = new Uri("http://ai-service"),
            Timeout = timeout ?? TimeSpan.FromSeconds(10),
        });

    private static async Task<HttpResponseMessage> NeverAnswers(HttpRequestMessage _, CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        throw new InvalidOperationException("Not reached.");
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    /// <summary>Takes the place of the network, so no request leaves the test.</summary>
    private class FakePythonService(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) => answer(request, cancellationToken);
    }
}
