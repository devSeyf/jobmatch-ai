using System.Text.Json;
using JobMatch.Api.Llm;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace JobMatch.Api.Jobs;

/// <summary>Asks the language model to turn a job posting into <see cref="JobRequirements"/>.</summary>
public class JobRequirementsExtractor(IChatCompletionService chat, TimeSpan? timeout = null)
{
    // The library retries by itself when the model is busy. This limits the total wait.
    private readonly TimeSpan _timeout = timeout ?? TimeSpan.FromSeconds(30);

    // The prompt lives in its own file, so we can change and compare prompts without touching code.
    private static readonly string Prompt = File.ReadAllText(
        Path.Combine(AppContext.BaseDirectory, "Prompts", "extract-requirements.md"));

    private static readonly OpenAIPromptExecutionSettings Settings = new()
    {
        // Structured output: the model can only answer with JSON that fits this type.
        ResponseFormat = typeof(JobRequirements),
        // We copy facts out of a text. That needs no creativity and little thinking.
        Temperature = 0,
        ReasoningEffort = "low",
    };

    public async Task<JobRequirements> ExtractAsync(string posting, CancellationToken cancellationToken)
    {
        // System message = our rules. User message = the text to work on.
        var messages = new ChatHistory(Prompt);
        messages.AddUserMessage(posting);

        // Stops when the user leaves or when the time is up, whichever comes first.
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(_timeout);

        try
        {
            var answer = await chat.GetChatMessageContentAsync(
                messages, Settings, cancellationToken: limit.Token);

            return JsonSerializer.Deserialize<JobRequirements>(answer.Content ?? "")
                ?? throw new JsonException("The model returned an empty answer.");
        }
        catch (Exception exception) when (IsModelFailure(exception, cancellationToken))
        {
            throw new LlmException("The model did not give a usable answer.", exception);
        }
    }

    // The same rule as in AiServiceClient: a timeout is a failure, a user who leaves is not.
    // AggregateException is what the library throws when every retry failed to connect.
    private static bool IsModelFailure(Exception exception, CancellationToken cancellationToken) =>
        exception is HttpOperationException or AggregateException or JsonException
        || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested);
}
