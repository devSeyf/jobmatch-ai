using System.ClientModel;
using System.ClientModel.Primitives;
using JobMatch.Api.Llm;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using OpenAI;

namespace JobMatch.Api.Tests;

public class StructuredExtractorTests
{
    [Fact]
    public async Task Reports_a_model_failure_when_the_provider_cannot_be_reached()
    {
        var extractor = CreateExtractor(_ => throw new HttpRequestException("No such host"));

        await Assert.ThrowsAsync<LlmException>(() => Extract(extractor));
    }

    [Fact]
    public async Task Reports_a_model_failure_when_the_answer_takes_too_long()
    {
        var extractor = CreateExtractor(NeverAnswers, timeout: TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAsync<LlmException>(() => Extract(extractor));
    }

    [Fact]
    public async Task Is_not_a_model_failure_when_the_user_cancels()
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Extract(CreateExtractor(NeverAnswers), cancellation.Token));
    }

    private static Task<Answer> Extract(StructuredExtractor extractor, CancellationToken cancellationToken = default) =>
        extractor.ExtractAsync<Answer>("extract-requirements", "A posting", cancellationToken);

    private record Answer(string Title);

    private static async Task<HttpResponseMessage> NeverAnswers(CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        throw new InvalidOperationException("Not reached.");
    }

    // Built like in Program.cs, with one retry so the tests stay fast.
    private static StructuredExtractor CreateExtractor(
        Func<CancellationToken, Task<HttpResponseMessage>> answer, TimeSpan? timeout = null)
    {
        var client = new OpenAIClient(new ApiKeyCredential("test-key"), new OpenAIClientOptions
        {
            Transport = new HttpClientPipelineTransport(new HttpClient(new FakeNetwork(answer))),
            RetryPolicy = new ClientRetryPolicy(maxRetries: 1),
        });
        return new StructuredExtractor(new OpenAIChatCompletionService("gpt-test", client), timeout);
    }

    private class FakeNetwork(Func<CancellationToken, Task<HttpResponseMessage>> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) => answer(cancellationToken);
    }
}
