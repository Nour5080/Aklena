namespace Aklena.Application.Common;

/// <summary>The requested item does not exist. The message is shown to the caller.</summary>
public class NotFoundException(string message) : Exception(message);
