using System.ClientModel;
using System.ClientModel.Primitives;
using JobMatch.Api.Jobs;
using JobMatch.Api.Llm;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using OpenAI;

namespace JobMatch.Api.Tests;

public class JobRequirementsExtractorTests
{
    [Fact]
    public async Task Reports_a_model_failure_when_the_provider_cannot_be_reached()
    {
        var extractor = CreateExtractor(_ => throw new HttpRequestException("No such host"));

        await Assert.ThrowsAsync<LlmException>(() => extractor.ExtractAsync("A posting", CancellationToken.None));
    }

    [Fact]
    public async Task Reports_a_model_failure_when_the_answer_takes_too_long()
    {
        var extractor = CreateExtractor(NeverAnswers, timeout: TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAsync<LlmException>(() => extractor.ExtractAsync("A posting", CancellationToken.None));
    }

    [Fact]
    public async Task Is_not_a_model_failure_when_the_user_cancels()
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateExtractor(NeverAnswers).ExtractAsync("A posting", cancellation.Token));
    }

    private static async Task<HttpResponseMessage> NeverAnswers(CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        throw new InvalidOperationException("Not reached.");
    }

    // Built like in Program.cs, with one retry so the tests stay fast.
    private static JobRequirementsExtractor CreateExtractor(
        Func<CancellationToken, Task<HttpResponseMessage>> answer, TimeSpan? timeout = null)
    {
        var client = new OpenAIClient(new ApiKeyCredential("test-key"), new OpenAIClientOptions
        {
            Transport = new HttpClientPipelineTransport(new HttpClient(new FakeProvider(answer))),
            RetryPolicy = new ClientRetryPolicy(maxRetries: 1),
        });
        return new JobRequirementsExtractor(new OpenAIChatCompletionService("gpt-test", client), timeout);
    }

    private class FakeProvider(Func<CancellationToken, Task<HttpResponseMessage>> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) => answer(cancellationToken);
    }
}
