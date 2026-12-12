namespace Aklena.Application.Common;

/// <summary>The request clashes with a change someone else made first. The message is shown to the caller.</summary>
public class ConflictException(string message) : Exception(message);
