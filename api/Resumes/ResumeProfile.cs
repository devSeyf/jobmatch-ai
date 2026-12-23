namespace JobMatch.Api.Resumes;

/// <summary>What a resume says about a person. The model must answer in exactly this shape.</summary>
public record ResumeProfile(
    IReadOnlyList<string> Skills,
    IReadOnlyList<WorkExperience> Experience,
    IReadOnlyList<Project> Projects);

// Dates are text, because resumes write them in many ways: "2023", "Mar 2024", "Present".
public record WorkExperience(string? Title, string? Company, string? Start, string? End, string? Summary);

public record Project(string? Name, string? Description, IReadOnlyList<string> Technologies);
