using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using JobMatch.Api.Resumes;

namespace JobMatch.Api.Tests;

public class ResumeProfileTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string GoodAnswer =
        """
        {"Skills":["C#","Docker"],
         "Experience":[{"Title":"Intern","Company":"Acme","Start":"2024","End":null,"Summary":null}],
         "Projects":[{"Name":"Shop API","Description":"An online shop.","Technologies":["C#"]}]}
        """;

    [Fact]
    public async Task Returns_the_profile_from_the_model()
    {
        var response = await Extract("My resume", new FakeProvider(HttpStatusCode.OK, FakeProvider.Answer(GoodAnswer)));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var profile = await response.Content.ReadFromJsonAsync<ResumeProfile>();
        Assert.Equal(["C#", "Docker"], profile!.Skills);
        Assert.Equal(new WorkExperience("Intern", "Acme", "2024", null, null), Assert.Single(profile.Experience));
        var project = Assert.Single(profile.Projects);
        Assert.Equal("Shop API", project.Name);
        Assert.Equal(["C#"], project.Technologies);
    }

    [Fact]
    public async Task Sends_the_resume_prompt_and_schema()
    {
        var provider = new FakeProvider(HttpStatusCode.OK, FakeProvider.Answer(GoodAnswer));

        await Extract("My resume", provider);

        var request = JsonNode.Parse(provider.LastRequest!)!;
        Assert.Contains("You read resumes", request["messages"]![0]!["content"]!.ToString());
        Assert.Equal("My resume", request["messages"]![1]!["content"]!.ToString());
        Assert.Contains("Technologies", request["response_format"]!["json_schema"]!["schema"]!.ToJsonString());
    }

    [Fact]
    public async Task Returns_503_without_internal_details_when_the_provider_fails()
    {
        var response = await Extract(
            "My resume", new FakeProvider(HttpStatusCode.Unauthorized, """{"error":{"message":"secret detail"}}"""));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.DoesNotContain("secret", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Rejects_an_empty_resume_without_calling_the_model()
    {
        var provider = new FakeProvider(HttpStatusCode.OK, FakeProvider.Answer(GoodAnswer));

        var response = await Extract(" ", provider);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(provider.LastRequest);
    }

    private Task<HttpResponseMessage> Extract(string text, FakeProvider provider) =>
        factory.CreateClient(provider).PostAsJsonAsync("/resumes/profile", new { text });
}
