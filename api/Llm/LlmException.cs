namespace JobMatch.Api.Llm;

/// <summary>The language model is down, too slow, or gave an answer we cannot use.</summary>
public class LlmException(string message, Exception inner) : Exception(message, inner);
