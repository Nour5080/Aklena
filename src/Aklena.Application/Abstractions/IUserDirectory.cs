namespace Aklena.Application.Abstractions;

/// <summary>Reads public user facts that live with Identity in Infrastructure. Never exposes emails.</summary>
public interface IUserDirectory
{
    /// <returns>Display name per user id; ids with no user are missing.</returns>
    Task<IReadOnlyDictionary<Guid, string>> DisplayNamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct);
}
