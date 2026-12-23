using System.Text.Json.Serialization;

namespace JobMatch.Api.Jobs;

/// <summary>
/// What a job posting asks for. The model must answer in exactly this shape:
/// Semantic Kernel turns this record into the JSON schema we send with the request.
/// </summary>
public record JobRequirements(
    string? Title,
    Seniority? Seniority,
    IReadOnlyList<string> RequiredSkills,
    IReadOnlyList<string> NiceToHave,
    int? YearsExperience);

[JsonConverter(typeof(JsonStringEnumConverter<Seniority>))]
public enum Seniority { Intern, Junior, Mid, Senior, Lead }
