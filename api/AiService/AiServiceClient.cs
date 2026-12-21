using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace JobMatch.Api.AiService;

/// <summary>The only class that knows how to talk to the Python service.</summary>
public class AiServiceClient(HttpClient http)
{
    public async Task<ParsedResume> ParseResumeAsync(Stream pdf, CancellationToken cancellationToken)
    {
        var file = new StreamContent(pdf);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");

        // "file" must match the parameter name of parse() in main.py.
        // We send a fixed file name: Python does not need the real one.
        using var form = new MultipartFormDataContent { { file, "file", "resume.pdf" } };

        try
        {
            using var response = await http.PostAsync("parse", form, cancellationToken);

            // 422 means Python read the request but cannot use this file.
            if (response.StatusCode == HttpStatusCode.UnprocessableEntity)
            {
                var error = await ReadJsonAsync<ErrorResponse>(response, cancellationToken);
                throw new ResumeRejectedException(error.Detail);
            }

            response.EnsureSuccessStatusCode();
            return await ReadJsonAsync<ParsedResume>(response, cancellationToken);
        }
        catch (Exception exception) when (IsServiceFailure(exception, cancellationToken))
        {
            throw new AiServiceException("The AI service did not give a usable answer.", exception);
        }
    }

    private static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken) =>
        await response.Content.ReadFromJsonAsync<T>(cancellationToken)
            ?? throw new JsonException("The AI service returned an empty answer.");

    // HttpClient reports a timeout as TaskCanceledException, the same type as when the user
    // leaves the page. Only the timeout is a failure of the Python service.
    private static bool IsServiceFailure(Exception exception, CancellationToken cancellationToken) =>
        exception is HttpRequestException or JsonException
        || (exception is TaskCanceledException && !cancellationToken.IsCancellationRequested);

    // FastAPI puts its error message in a field named "detail".
    private record ErrorResponse(string Detail);
}
