namespace Aklena.Application.Common;

/// <summary>
/// An external service failed. The message is shown to the caller, so put technical details in the inner exception.
/// </summary>
public class UpstreamUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
