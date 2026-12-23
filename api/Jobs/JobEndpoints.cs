using JobMatch.Api.Llm;
using Microsoft.AspNetCore.Http.HttpResults;

namespace JobMatch.Api.Jobs;

public static class JobEndpoints
{
    public static void MapJobEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/jobs/requirements", ExtractRequirementsAsync)
            .WithTags("Jobs")
            .WithSummary("Send the text of a job posting and get its requirements back.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
    }

    private static async Task<Results<Ok<JobRequirements>, ProblemHttpResult>> ExtractRequirementsAsync(
        JobPosting posting,
        StructuredExtractor extractor,
        ILogger<StructuredExtractor> logger,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(posting.Text) || posting.Text.Length > StructuredExtractor.MaxTextLength)
        {
            return TypedResults.Problem(
                $"The posting must have between 1 and {StructuredExtractor.MaxTextLength} characters.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        try
        {
            return TypedResults.Ok(await extractor.ExtractAsync<JobRequirements>(
                "extract-requirements", posting.Text, cancellationToken));
        }
        catch (LlmException exception)
        {
            logger.LogError(exception, "Could not extract job requirements.");
            return TypedResults.Problem(
                "Reading job postings is not available right now. Please try again later.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }

    private record JobPosting(string? Text);
}
