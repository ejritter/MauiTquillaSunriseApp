namespace MauiTquillaSunrise.ViewModel;

/// <summary>
/// Server management: add a server, re-apply credentials, filter by domain and free text, and
/// remove a multi-selection after confirmation.
/// </summary>
public sealed partial class ServersViewModel : ObservableObject, IDisposable
{
    /// <summary>How long typing must pause before the search runs on its own.</summary>
    private static readonly TimeSpan SearchIdleDelay = TimeSpan.FromSeconds(3);

    private readonly IServerService _serverService;
    private readonly ICredentialService _credentialService;
    private readonly IDialogService _dialogService;

    /// <summary>Unfiltered servers for <see cref="SelectedDomain"/>; <see cref="Servers"/> is the filtered projection.</summary>
    private readonly List<ServerModel> _domainServers = [];

    private CancellationTokenSource? _searchDebounceCts;
    private bool _isDisposed;
    private bool _hasLoaded;

    public ServersViewModel(
        IServerService serverService,
        ICredentialService credentialService,
        IDialogService dialogService)
    {
        _serverService = serverService;
        _credentialService = credentialService;
        _dialogService = dialogService;

        ServerText = string.Empty;
        SearchText = string.Empty;

        _credentialService.CredentialsChanged += OnCredentialsChanged;
    }

    public string Title
    {
        get
        {
            return "Servers";
        }
    }

    public ObservableCollection<DomainModel> Domains { get; } = [];

    /// <summary>The filtered rows shown by the CollectionView.</summary>
    public ObservableCollection<ServerModel> Servers { get; } = [];

    /// <summary>
    /// Bound to <c>CollectionView.SelectedItems</c>, which hands back boxed items.
    /// </summary>
    /// <remarks>
    /// That property binds <c>OneWayToSource</c> by default, so the CollectionView assigns its own
    /// list here rather than filling one of ours — hence a settable property. It then mutates that
    /// same instance in place without re-assigning, which is why selection changes are picked up
    /// through <see cref="SelectionChangedCommand"/> instead of a property-changed hook. Holding
    /// the live instance also lets the view's selection be cleared after a delete.
    /// </remarks>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyCanExecuteChangedFor(nameof(RemoveSelectedServersCommand))]
    public partial IList<object>? SelectedServers { get; set; }

    [ObservableProperty]
    public partial DomainModel? SelectedDomain { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddServerCommand))]
    public partial string ServerText { get; set; }

    [ObservableProperty]
    public partial string SearchText { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddServerCommand))]
    [NotifyCanExecuteChangedFor(nameof(UpdateAllCredentialsCommand))]
    [NotifyCanExecuteChangedFor(nameof(RemoveSelectedServersCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadCommand))]
    public partial bool IsBusy { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ServerStringCount))]
    public partial int ServerCount { get; private set; }

    public string ServerStringCount
    {
        get
        {
            return $"Server Count: {ServerCount}";
        }
    }

    /// <summary>True while a text filter is narrowing the list, so the view can offer a reset.</summary>
    public bool IsFiltered
    {
        get
        {
            return !string.IsNullOrWhiteSpace(SearchText);
        }
    }

    /// <summary>Placeholder shown by the CollectionView, distinguishing empty from filtered-empty.</summary>
    public string EmptyMessage
    {
        get
        {
            return IsFiltered
                ? $"No servers match \"{SearchText.Trim()}\"."
                : "Vault currently empty";
        }
    }

    public bool HasSelection
    {
        get
        {
            return SelectedServers is { Count: > 0 };
        }
    }

    /// <summary>Credentials must exist before any cmdkey write is attempted.</summary>
    public bool HasCredentials
    {
        get
        {
            return _credentialService.IsComplete;
        }
    }

    /// <summary>
    /// Runs the initial load exactly once, on first arrival at the page.
    /// </summary>
    /// <remarks>
    /// This is called by the nav host rather than raised from a page lifecycle event or a
    /// <c>Loaded</c> behaviour: the nav bar drains this page's content and re-parents it, so
    /// neither the page's lifecycle events nor a <c>Loaded</c> handler on the content root are
    /// raised, and the server list would stay empty until the user pressed Reload.
    /// </remarks>
    public void EnsureLoaded()
    {
        if (_hasLoaded)
        {
            return;
        }

        _hasLoaded = true;

        if (LoadCommand.CanExecute(null))
        {
            LoadCommand.Execute(null);
        }
    }

    private bool CanLoad()
    {
        return !IsBusy;
    }

    [RelayCommand(CanExecute = nameof(CanLoad))]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;
        try
        {
            var result = await _serverService.LoadAsync(cancellationToken);

            await MainThread.InvokeOnMainThreadAsync(RefreshDomains);

            if (!string.IsNullOrEmpty(result.Error))
            {
                await _dialogService.AlertAsync("Error!", result.Error, cancellationToken: cancellationToken);
                return;
            }

            if (result.InvalidServers.Count > 0)
            {
                await _dialogService.AlertAsync(
                    "Warning!",
                    "Cannot manage the following servers:",
                    result.InvalidServers,
                    cancellationToken);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanAddServer()
    {
        return !IsBusy
            && !string.IsNullOrWhiteSpace(ServerText)
            && _credentialService.IsComplete;
    }

    [RelayCommand(CanExecute = nameof(CanAddServer))]
    private async Task AddServerAsync(CancellationToken cancellationToken)
    {
        var requested = ServerText.Trim();

        IsBusy = true;
        try
        {
            var server = await _serverService.AddServerAsync(requested, cancellationToken);

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                ServerText = string.Empty;
                RefreshDomains();
                SelectDomain(server.DomainName);
            });

            await _dialogService.AlertAsync(
                "Add Server",
                $"{requested} is now managed.",
                cancellationToken: cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            var errorMessage = new StringBuilder();
            errorMessage.AppendLine("Cannot add server:");
            errorMessage.AppendLine($"\t{requested}");
            errorMessage.AppendLine("Error:");
            errorMessage.AppendLine($"\t{ex.Message}");

            await _dialogService.AlertAsync("Error!", errorMessage.ToString(), cancellationToken: cancellationToken);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanUpdateAllCredentials()
    {
        return !IsBusy && _credentialService.IsComplete;
    }

    [RelayCommand(CanExecute = nameof(CanUpdateAllCredentials))]
    private async Task UpdateAllCredentialsAsync(CancellationToken cancellationToken)
    {
        var targets = Servers.ToList();
        if (targets.Count == 0)
        {
            await _dialogService.AlertAsync(
                "Updating Credentials",
                "There are no servers to update.",
                cancellationToken: cancellationToken);
            return;
        }

        var confirmed = await _dialogService.ConfirmAsync(
            "Updating Credentials",
            $"Update servers for selected domain: {SelectedDomain?.DomainName}?",
            targets,
            cancellationToken);

        if (!confirmed)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var errors = await _serverService.ApplyCredentialsAsync(targets, cancellationToken);

            if (errors.Count == 0)
            {
                await _dialogService.AlertAsync(
                    "Updating Credentials",
                    "Done.",
                    cancellationToken: cancellationToken);
                return;
            }

            var report = new StringBuilder();
            foreach (var error in errors)
            {
                report.AppendLine(error);
            }

            await _dialogService.AlertAsync("Error", report.ToString(), cancellationToken: cancellationToken);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanRemoveSelectedServers()
    {
        return !IsBusy && HasSelection;
    }

    [RelayCommand(CanExecute = nameof(CanRemoveSelectedServers))]
    private async Task RemoveSelectedServersAsync(CancellationToken cancellationToken)
    {
        var targets = SelectedServers?.OfType<ServerModel>().ToList() ?? [];
        if (targets.Count == 0)
        {
            return;
        }

        // The confirmation lists exactly the servers about to be deleted, unchanged from before.
        var message = new StringBuilder();
        message.AppendLine($"Removing servers from domain:\n\t{SelectedDomain?.DomainName}");
        message.AppendLine($"Servers selected:\t{targets.Count}");

        var confirmed = await _dialogService.ConfirmAsync(
            "Warning!",
            message.ToString(),
            targets,
            cancellationToken);

        if (!confirmed)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var report = new StringBuilder();

            foreach (var server in targets)
            {
                if (!await _serverService.ServerExistsAsync(server, cancellationToken))
                {
                    report.AppendLine($"{server.ServerName} could not be found.");
                    continue;
                }

                await _serverService.RemoveServerAsync(server, cancellationToken);
            }

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                // Mutating the CollectionView's own list is what actually clears its selection.
                SelectedServers?.Clear();

                // If the active domain lost its last server the service dropped it, and
                // RefreshDomains falls back to the ###-ALL-### entry.
                RefreshDomains();
                OnSelectionChanged();
            });

            report.AppendLine("Done.");
            await _dialogService.AlertAsync("Warning!", report.ToString(), cancellationToken: cancellationToken);
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Runs the filter immediately — bound to the search bar's Return key.</summary>
    [RelayCommand]
    private void Search()
    {
        CancelSearchDebounce();
        ApplyFilter();
    }

    /// <summary>
    /// Receives the CollectionView's live selection list and keeps selection-dependent state in
    /// step with it.
    /// </summary>
    [RelayCommand]
    private void SelectionChanged(object? selectedItems)
    {
        SelectedServers = selectedItems as IList<object>;
        OnSelectionChanged();
    }

    partial void OnSelectedDomainChanged(DomainModel? value)
    {
        RefreshDomainServers();
    }

    /// <summary>
    /// Restarts the idle timer on every keystroke, so the search fires once, three seconds after
    /// typing stops, rather than once per character.
    /// </summary>
    partial void OnSearchTextChanged(string value)
    {
        OnPropertyChanged(nameof(IsFiltered));
        OnPropertyChanged(nameof(EmptyMessage));
        RestartSearchDebounce();
    }

    private void RestartSearchDebounce()
    {
        CancelSearchDebounce();

        _searchDebounceCts = new CancellationTokenSource();
        _ = RunSearchAfterIdleAsync(_searchDebounceCts.Token);
    }

    private void CancelSearchDebounce()
    {
        _searchDebounceCts?.Cancel();
        _searchDebounceCts?.Dispose();
        _searchDebounceCts = null;
    }

    private async Task RunSearchAfterIdleAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(SearchIdleDelay, cancellationToken);
            await MainThread.InvokeOnMainThreadAsync(ApplyFilter);
        }
        catch (OperationCanceledException)
        {
            // Superseded by a newer keystroke, or by Return running the search immediately.
        }
    }

    /// <summary>
    /// Projects <see cref="_domainServers"/> into <see cref="Servers"/>. An empty search box
    /// clears the filter and restores every server in the selected domain.
    /// </summary>
    private void ApplyFilter()
    {
        var query = SearchText?.Trim();

        IEnumerable<ServerModel> matches = _domainServers;

        if (!string.IsNullOrEmpty(query))
        {
            matches = _domainServers.Where(server => Matches(server, query));
        }

        Servers.Clear();
        foreach (var server in matches)
        {
            Servers.Add(server);
        }

        ServerCount = Servers.Count;
        OnPropertyChanged(nameof(IsFiltered));
        OnPropertyChanged(nameof(EmptyMessage));
    }

    private static bool Matches(ServerModel server, string query)
    {
        return Contains(server.ServerName, query)
            || Contains(server.DomainName, query)
            || Contains(server.Port, query);
    }

    private static bool Contains(string? value, string query)
    {
        return value is not null
            && value.Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    private void RefreshDomains()
    {
        var previousDomainName = SelectedDomain?.DomainName;

        Domains.Clear();
        foreach (var domain in _serverService.Domains)
        {
            Domains.Add(domain);
        }

        // Falls back to the first entry (###-ALL-###) when the previous domain no longer exists.
        SelectedDomain = Domains.FirstOrDefault(domain =>
                             string.Equals(domain.DomainName, previousDomainName, StringComparison.OrdinalIgnoreCase))
                         ?? Domains.FirstOrDefault();

        // SelectedDomain may be unchanged by reference, which would suppress the change
        // notification, so refresh the projection explicitly.
        RefreshDomainServers();
    }

    private void SelectDomain(string domainName)
    {
        var domain = Domains.FirstOrDefault(candidate =>
            string.Equals(candidate.DomainName, domainName, StringComparison.OrdinalIgnoreCase));

        if (domain is not null)
        {
            SelectedDomain = domain;
        }
    }

    private void RefreshDomainServers()
    {
        _domainServers.Clear();

        if (SelectedDomain is not null)
        {
            _domainServers.AddRange(_serverService.GetServers(SelectedDomain.DomainName));
        }

        ApplyFilter();
    }

    private void OnSelectionChanged()
    {
        OnPropertyChanged(nameof(HasSelection));
        RemoveSelectedServersCommand.NotifyCanExecuteChanged();
    }

    private void OnCredentialsChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(HasCredentials));
        AddServerCommand.NotifyCanExecuteChanged();
        UpdateAllCredentialsCommand.NotifyCanExecuteChanged();
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _credentialService.CredentialsChanged -= OnCredentialsChanged;
        CancelSearchDebounce();
    }
}
