using JobMatch.Api.AiService;
using Microsoft.AspNetCore.Http.HttpResults;

namespace JobMatch.Api.Resumes;

public static class ResumeEndpoints
{
    public static void MapResumeEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/resumes", UploadAsync)
            .WithTags("Resumes")
            .WithSummary("Upload a PDF resume and get its text back.")
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            // .NET asks for an anti-forgery token on every form upload. That protects sites that
            // log users in with cookies. We have no cookies, so there is nothing to protect.
            .DisableAntiforgery();
    }

    // The parameter name "file" is also the name of the form field.
    private static async Task<Results<Ok<ParsedResume>, ProblemHttpResult>> UploadAsync(
        IFormFile file,
        AiServiceClient aiService,
        ILogger<AiServiceClient> logger,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var pdf = file.OpenReadStream();
            return TypedResults.Ok(await aiService.ParseResumeAsync(pdf, cancellationToken));
        }
        catch (ResumeRejectedException exception)
        {
            // The user can fix this one, so we tell them what is wrong.
            return TypedResults.Problem(
                exception.Message, statusCode: StatusCodes.Status422UnprocessableEntity);
        }
        catch (AiServiceException exception)
        {
            // The user cannot fix this one. The real cause goes to our log, not to them.
            logger.LogError(exception, "Could not parse a resume.");
            return TypedResults.Problem(
                "Reading resumes is not available right now. Please try again later.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }
}
