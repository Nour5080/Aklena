namespace Aklena.Domain.Common;

/// <summary>A business rule was broken. The message is safe to show to the caller.</summary>
public class DomainException(string message) : Exception(message);
