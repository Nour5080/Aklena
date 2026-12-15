namespace Aklena.Application.Abstractions;

/// <summary>Reads public user facts that live with Identity in Infrastructure. Never exposes emails.</summary>
public interface IUserDirectory
{
    /// <returns>Display name per user id; ids with no user are missing.</returns>
    Task<IReadOnlyDictionary<Guid, string>> DisplayNamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct);

    /// <summary>Whether one of these users has this display name. The database compares, so case does not matter.</summary>
    Task<bool> AnyHasNameAsync(IReadOnlyCollection<Guid> userIds, string displayName, CancellationToken ct);
}
