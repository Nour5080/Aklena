namespace Aklena.Application.Common;

/// <summary>The caller is known but may not do this (403). The message is shown to the caller.</summary>
public class ForbiddenException(string message) : Exception(message);
