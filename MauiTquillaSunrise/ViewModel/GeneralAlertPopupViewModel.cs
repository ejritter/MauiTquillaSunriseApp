namespace MauiTquillaSunrise.ViewModel;

/// <summary>
/// Backs the shared alert / confirmation popup. When <see cref="ShowCancel"/> is set the popup is
/// a confirmation and returns the user's answer; otherwise it is an acknowledge-only alert.
/// </summary>
public sealed partial class GeneralAlertPopupViewModel : ObservableObject, IQueryAttributable
{
    private readonly IPopupService _popupService;

    public GeneralAlertPopupViewModel(IPopupService popupService)
    {
        _popupService = popupService;

        Title = string.Empty;
        Message = string.Empty;
        Servers = [];
        ShowCancel = true;
    }

    [ObservableProperty]
    public partial string Title { get; set; }

    [ObservableProperty]
    public partial string Message { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasServers))]
    public partial ObservableCollection<ServerModel> Servers { get; set; }

    [ObservableProperty]
    public partial bool ShowCancel { get; set; }

    /// <summary>Lets the view collapse the server list entirely for plain messages.</summary>
    public bool HasServers
    {
        get
        {
            return Servers.Count > 0;
        }
    }

    [RelayCommand]
    private async Task OkayClickedAsync()
    {
        await _popupService.ClosePopupAsync(page: Shell.Current, result: true);
    }

    [RelayCommand]
    private async Task CancelClickedAsync()
    {
        await _popupService.ClosePopupAsync(page: Shell.Current, result: false);
    }

    /// <summary>
    /// Reads the popup parameters. Every key is optional — the previous implementation cast each
    /// one unconditionally and threw when a caller omitted any of them.
    /// </summary>
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(nameof(Title), out var title) && title is string titleText)
        {
            Title = titleText;
        }

        if (query.TryGetValue(nameof(Message), out var message) && message is string messageText)
        {
            Message = messageText;
        }

        if (query.TryGetValue(nameof(Servers), out var servers) && servers is IEnumerable<ServerModel> serverList)
        {
            Servers = serverList.ToObservableCollection();
        }

        if (query.TryGetValue(nameof(ShowCancel), out var showCancel) && showCancel is bool showCancelValue)
        {
            ShowCancel = showCancelValue;
        }
    }
}
