using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using JobMatch.Api.Jobs;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace JobMatch.Api.Tests;

/// <summary>Everything is real, including Semantic Kernel. Only the model's server is fake.</summary>
public class JobEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string GoodAnswer =
        """{"Title":"Backend Developer","Seniority":"Junior","RequiredSkills":["C#"],"NiceToHave":["Azure"],"YearsExperience":null}""";

    [Fact]
    public async Task Returns_the_requirements_from_the_model()
    {
        var response = await Extract("We need a junior C# developer.", new FakeProvider(HttpStatusCode.OK, Answer(GoodAnswer)));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var job = await response.Content.ReadFromJsonAsync<JobRequirements>();
        Assert.Equal("Backend Developer", job!.Title);
        Assert.Equal(Seniority.Junior, job.Seniority);
        Assert.Equal(["C#"], job.RequiredSkills);
        Assert.Equal(["Azure"], job.NiceToHave);
        Assert.Null(job.YearsExperience);
    }

    [Fact]
    public async Task Sends_our_prompt_the_posting_and_a_strict_schema()
    {
        var provider = new FakeProvider(HttpStatusCode.OK, Answer(GoodAnswer));

        await Extract("We need a junior C# developer.", provider);

        var request = JsonNode.Parse(provider.LastRequest!)!;
        Assert.Equal("gpt-test", (string?)request["model"]);
        Assert.Equal("system", (string?)request["messages"]![0]!["role"]);
        Assert.Contains("Do not guess", request["messages"]![0]!["content"]!.ToString());
        Assert.Equal("user", (string?)request["messages"]![1]!["role"]);
        Assert.Contains("junior C# developer", request["messages"]![1]!["content"]!.ToString());

        var schema = request["response_format"]!["json_schema"]!;
        Assert.True((bool?)schema["strict"]);
        Assert.Contains("RequiredSkills", schema["schema"]!["required"]!.ToJsonString());
        Assert.Contains("Junior", schema["schema"]!["properties"]!["Seniority"]!.ToJsonString());
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, """{"error":{"message":"secret detail"}}""")]
    [InlineData(HttpStatusCode.TooManyRequests, """{"error":{"message":"secret detail"}}""")]
    public async Task Returns_503_without_internal_details_when_the_provider_fails(HttpStatusCode status, string body)
    {
        var response = await Extract("A posting", new FakeProvider(status, body));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.DoesNotContain("secret", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("")] // for example when the model refuses to answer
    [InlineData("""{"Title":"Backend Dev""")] // cut off in the middle
    public async Task Returns_503_when_the_answer_is_not_usable(string answer)
    {
        var response = await Extract("A posting", new FakeProvider(HttpStatusCode.OK, Answer(answer)));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("too long")]
    public async Task Rejects_an_empty_or_huge_posting_without_calling_the_model(string? text)
    {
        var provider = new FakeProvider(HttpStatusCode.OK, Answer(GoodAnswer));

        var response = await Extract(text == "too long" ? new string('a', 20_001) : text, provider);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(provider.LastRequest);
    }

    private async Task<HttpResponseMessage> Extract(string? text, FakeProvider provider)
    {
        var api = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<IChatCompletionService>(
                new OpenAIChatCompletionService("gpt-test", "test-key", httpClient: new HttpClient(provider)))));

        return await api.CreateClient().PostAsJsonAsync("/jobs/requirements", new { text });
    }

    /// <summary>The model's text, wrapped the way the provider sends it.</summary>
    private static string Answer(string content) => JsonSerializer.Serialize(new
    {
        id = "1",
        @object = "chat.completion",
        created = 1,
        model = "gpt-test",
        choices = new[] { new { index = 0, finish_reason = "stop", message = new { role = "assistant", content } } },
    });

    private class FakeProvider(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public string? LastRequest { get; private set; }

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
}
