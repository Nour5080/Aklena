namespace Aklena.Domain.Common;

/// <summary>
/// The request is valid but the current state does not allow it (e.g. the party is full or closed).
/// Mapped to 409. The message is safe to show to the caller.
/// </summary>
public class StateConflictException(string message) : Exception(message);
