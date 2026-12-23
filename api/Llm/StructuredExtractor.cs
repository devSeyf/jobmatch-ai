using System.Text.Json;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace JobMatch.Api.Llm;

/// <summary>Asks the language model to read a text and answer in the shape of a C# type.</summary>
public class StructuredExtractor(IChatCompletionService chat, TimeSpan? timeout = null)
{
    /// <summary>Longer than any normal posting or resume. We pay for every word we send.</summary>
    public const int MaxTextLength = 20_000;

    // The library retries by itself when the model is busy. This limits the total wait.
    private readonly TimeSpan _timeout = timeout ?? TimeSpan.FromSeconds(30);

    /// <param name="promptName">The name of a file in the Prompts folder, without ".md".</param>
    /// <param name="text">The text to read.</param>
    public async Task<T> ExtractAsync<T>(string promptName, string text, CancellationToken cancellationToken)
    {
        // The prompts live in their own files, so we can change and compare them without touching code.
        var prompt = await File.ReadAllTextAsync(
            Path.Combine(AppContext.BaseDirectory, "Prompts", $"{promptName}.md"), cancellationToken);

        // System message = our rules. User message = the text to work on.
        var messages = new ChatHistory(prompt);
        messages.AddUserMessage(text);

        var settings = new OpenAIPromptExecutionSettings
        {
            // Structured output: the model can only answer with JSON that fits this type.
            ResponseFormat = typeof(T),
            // We copy facts out of a text. That needs no creativity and little thinking.
            Temperature = 0,
            ReasoningEffort = "low",
        };

        // Stops when the user leaves or when the time is up, whichever comes first.
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(_timeout);

        try
        {
            var answer = await chat.GetChatMessageContentAsync(
                messages, settings, cancellationToken: limit.Token);

            return JsonSerializer.Deserialize<T>(answer.Content ?? "")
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
