using System.Net;
using System.Text;
using System.Text.Json;

namespace JobMatch.Api.Tests;

/// <summary>Takes the place of the model's server and remembers what we sent to it.</summary>
public class FakeProvider(HttpStatusCode status, string body) : HttpMessageHandler
{
    public string? LastRequest { get; private set; }

    /// <summary>The model's text, wrapped the way the provider sends it.</summary>
    public static string Answer(string content) => JsonSerializer.Serialize(new
    {
        id = "1",
        @object = "chat.completion",
        created = 1,
        model = "gpt-test",
        choices = new[] { new { index = 0, finish_reason = "stop", message = new { role = "assistant", content } } },
    });

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastRequest = await request.Content!.ReadAsStringAsync(cancellationToken);
        return new HttpResponseMessage(status)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
    }
}
