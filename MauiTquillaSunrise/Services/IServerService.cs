namespace MauiTquillaSunrise.Services;

/// <summary>Outcome of a <see cref="IServerService.LoadAsync"/> pass.</summary>
/// <param name="InvalidServers">
/// Credential targets that could not be parsed into <c>server.domain.tld:port</c> form, and so
/// cannot be managed by this app.
/// </param>
/// <param name="Error">A fatal error message, or <see langword="null"/> when the load succeeded.</param>
public sealed record ServerLoadResult(IReadOnlyList<ServerModel> InvalidServers, string? Error);

/// <summary>
/// Owns the set of managed servers and the domains they roll up into, and is the only thing
/// in the app that talks to <c>cmdkey</c>.
/// </summary>
/// <remarks>
/// Collections are returned as plain read-only lists rather than
/// <see cref="ObservableCollection{T}"/>: this service does its work on background threads, and
/// mutating a bound observable collection off the UI thread throws. ViewModels project these
/// snapshots into their own observable collections on the main thread.
/// </remarks>
public interface IServerService
{
    /// <summary>Name of the synthetic domain that aggregates every server.</summary>
    string AllDomainName { get; }

    /// <summary>Every known domain, with <see cref="AllDomainName"/> first.</summary>
    IReadOnlyList<DomainModel> Domains { get; }

    /// <summary>Servers belonging to <paramref name="domainName"/>; empty when unknown.</summary>
    IReadOnlyList<ServerModel> GetServers(string? domainName);

    /// <summary>Re-reads <c>cmdkey /list</c> and rebuilds the server and domain collections.</summary>
    Task<ServerLoadResult> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Parses <paramref name="serverText"/>, registers it if new, and writes its credential.
    /// Throws <see cref="InvalidDataException"/> when the text is not a valid server address.
    /// </summary>
    Task<ServerModel> AddServerAsync(string serverText, CancellationToken cancellationToken = default);

    /// <summary>True when <c>cmdkey</c> currently holds a credential for <paramref name="server"/>.</summary>
    Task<bool> ServerExistsAsync(ServerModel server, CancellationToken cancellationToken = default);

    /// <summary>Deletes the credential and drops the server from every collection.</summary>
    /// <returns>True when the owning domain became empty and was removed.</returns>
    Task<bool> RemoveServerAsync(ServerModel server, CancellationToken cancellationToken = default);

    /// <summary>Rewrites the credential of every supplied server using the current user.</summary>
    /// <returns>A message per server that could not be updated; empty when all succeeded.</returns>
    Task<IReadOnlyList<string>> ApplyCredentialsAsync(
        IEnumerable<ServerModel> servers,
        CancellationToken cancellationToken = default);
}
