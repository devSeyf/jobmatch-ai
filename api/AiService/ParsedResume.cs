namespace JobMatch.Api.AiService;

/// <summary>The answer from the Python service: the same shape as ParsedResume in parsing.py.</summary>
public record ParsedResume(string Text, int Pages);
