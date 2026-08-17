namespace MauiTquillaSunrise.Services;

/// <inheritdoc cref="IServerService"/>
public sealed class ServerService(ICmdKeyRunner cmdKeyRunner, ICredentialService credentialService) : IServerService
{
    public const string AllDomain = "###-ALL-###";

    private const string CmdKeyListCommand = "cmdkey /list";
    private const string DomainColonTarget = "Domain:target=";
    private const string NoCredentialsMarker = "* NONE *";

    private readonly List<ServerModel> _allServers = [];
    private readonly List<DomainModel> _domains = [];

    // Keyed by domain *name*, not by DomainModel: DomainModel is mutable and overrides neither
    // Equals nor GetHashCode, so using it as a key made lookups depend on reference identity.
    private readonly Dictionary<string, List<ServerModel>> _domainServers =
        new(StringComparer.OrdinalIgnoreCase);

    public string AllDomainName
    {
        get
        {
            return AllDomain;
        }
    }

    public IReadOnlyList<DomainModel> Domains
    {
        get
        {
            return _domains;
        }
    }

    public IReadOnlyList<ServerModel> GetServers(string? domainName)
    {
        if (string.IsNullOrEmpty(domainName))
        {
            return [];
        }

        return _domainServers.TryGetValue(domainName, out var servers)
            ? servers
            : [];
    }

    public async Task<ServerLoadResult> LoadAsync(CancellationToken cancellationToken = default)
    {
        _allServers.Clear();
        _domains.Clear();
        _domainServers.Clear();

        string listOutput;
        try
        {
            listOutput = await cmdKeyRunner.RunAsync(CmdKeyListCommand, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            return new ServerLoadResult([], $"'{CmdKeyListCommand}' encountered an error: {ex.Message}");
        }

        var invalidServers = new List<ServerModel>();

        foreach (var line in listOutput.Trim().Split('\n'))
        {
            if (!line.Contains(DomainColonTarget, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var currentLine = line.Trim();
            var separatorIndex = currentLine.IndexOf('=');
            if (separatorIndex < 0)
            {
                continue;
            }

            var target = currentLine[(separatorIndex + 1)..].Trim();
            if (string.IsNullOrEmpty(target))
            {
                continue;
            }

            try
            {
                Register(target.GetFullServerName().CreateServerModel());
            }
            catch (Exception)
            {
                // Not in server.domain.tld:port form — surfaced to the user as unmanageable.
                invalidServers.Add(new ServerModel { ServerName = target });
            }
        }

        RebuildIndexes();

        return new ServerLoadResult(invalidServers, null);
    }

    public async Task<ServerModel> AddServerAsync(string serverText, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serverText);

        // Throws InvalidDataException when the address is malformed; the caller reports it.
        var server = serverText.Trim().GetFullServerName().CreateServerModel();

        var existing = Find(server);
        if (existing is null)
        {
            Register(server);
            RebuildIndexes();
        }
        else
        {
            server = existing;
        }

        var errors = await ApplyCredentialsAsync([server], cancellationToken).ConfigureAwait(false);
        if (errors.Count > 0)
        {
            // The credential never landed, so do not leave a phantom entry behind.
            Unregister(server);
            RebuildIndexes();
            throw new InvalidOperationException(errors[0]);
        }

        return server;
    }

    public async Task<bool> ServerExistsAsync(ServerModel server, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(server);

        var output = await cmdKeyRunner
            .RunAsync(Utilities.FormatListCmdKey(server), cancellationToken)
            .ConfigureAwait(false);

        return !output.Contains(NoCredentialsMarker, StringComparison.OrdinalIgnoreCase);
    }

    public async Task<bool> RemoveServerAsync(ServerModel server, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(server);

        await cmdKeyRunner
            .RunAsync(Utilities.FormatDeleteCmdKey(FullName(server)), cancellationToken)
            .ConfigureAwait(false);

        var domainName = server.DomainName;
        Unregister(server);

        var domainIsEmpty = !_allServers.Any(candidate =>
            string.Equals(candidate.DomainName, domainName, StringComparison.OrdinalIgnoreCase));

        if (domainIsEmpty)
        {
            var domain = _domains.FirstOrDefault(candidate =>
                string.Equals(candidate.DomainName, domainName, StringComparison.OrdinalIgnoreCase));

            if (domain is not null)
            {
                _domains.Remove(domain);
            }
        }

        RebuildIndexes();

        return domainIsEmpty;
    }

    public async Task<IReadOnlyList<string>> ApplyCredentialsAsync(
        IEnumerable<ServerModel> servers,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(servers);

        var errors = new List<string>();

        foreach (var server in servers.ToList())
        {
            cancellationToken.ThrowIfCancellationRequested();

            // The full server.domain:port address, matching how the credential is later listed
            // and deleted. The previous code wrote the bare host name here, so the follow-up
            // existence check could never match and "Update All" always reported failure.
            var addCommand = Utilities.FormatAddCmdKey(
                FullName(server),
                credentialService.UserName,
                credentialService.Password);

            try
            {
                await cmdKeyRunner.RunAsync(addCommand, cancellationToken).ConfigureAwait(false);

                if (!await ServerExistsAsync(server, cancellationToken).ConfigureAwait(false))
                {
                    errors.Add($"Could not add a credential for {FullName(server)}.");
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                errors.Add($"{FullName(server)}: {ex.Message}");
            }
        }

        return errors;
    }

    private static string FullName(ServerModel server)
    {
        return $"{server.ServerName}.{server.DomainName}:{server.Port}";
    }

    private ServerModel? Find(ServerModel server)
    {
        return _allServers.FirstOrDefault(candidate =>
            string.Equals(candidate.ServerName, server.ServerName, StringComparison.OrdinalIgnoreCase)
            && string.Equals(candidate.DomainName, server.DomainName, StringComparison.OrdinalIgnoreCase));
    }

    private void Register(ServerModel server)
    {
        if (Find(server) is null)
        {
            _allServers.Add(server);
        }

        var domainExists = _domains.Any(candidate =>
            string.Equals(candidate.DomainName, server.DomainName, StringComparison.OrdinalIgnoreCase));

        if (!domainExists)
        {
            _domains.Add(new DomainModel { DomainName = server.DomainName });
        }
    }

    private void Unregister(ServerModel server)
    {
        var existing = Find(server);
        if (existing is not null)
        {
            _allServers.Remove(existing);
        }
    }

    /// <summary>
    /// Sorts the servers and domains, guarantees the synthetic all-domains entry sits first, and
    /// rebuilds the per-domain lookup.
    /// </summary>
    private void RebuildIndexes()
    {
        _allServers.Sort();

        var allDomain = _domains.FirstOrDefault(candidate =>
            string.Equals(candidate.DomainName, AllDomain, StringComparison.OrdinalIgnoreCase));

        if (allDomain is not null)
        {
            _domains.Remove(allDomain);
        }

        _domains.Sort();
        _domains.Insert(0, allDomain ?? new DomainModel { DomainName = AllDomain });

        _domainServers.Clear();
        _domainServers[AllDomain] = _allServers;

        foreach (var domain in _domains)
        {
            if (string.Equals(domain.DomainName, AllDomain, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            _domainServers[domain.DomainName] = _allServers
                .Where(server => string.Equals(server.DomainName, domain.DomainName, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
    }
}
