namespace JobMatch.Api.AiService;

/// <summary>The user's file cannot be used. The message is safe to show to the user.</summary>
public class ResumeRejectedException(string message) : Exception(message);

/// <summary>The Python service is down, too slow, or gave an answer we do not understand.</summary>
public class AiServiceException(string message, Exception inner) : Exception(message, inner);
