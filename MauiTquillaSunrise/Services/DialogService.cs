namespace MauiTquillaSunrise.Services;

/// <inheritdoc cref="IDialogService"/>
public sealed class DialogService(IPopupService popupService) : IDialogService
{
    public async Task<bool> ConfirmAsync(
        string title,
        string message,
        IEnumerable<ServerModel>? servers = null,
        CancellationToken cancellationToken = default)
    {
        return await ShowAlertPopupAsync(title, message, servers, showCancel: true, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task AlertAsync(
        string title,
        string message,
        IEnumerable<ServerModel>? servers = null,
        CancellationToken cancellationToken = default)
    {
        await ShowAlertPopupAsync(title, message, servers, showCancel: false, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task ShowCredentialsRequiredAsync(Page anchor, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(anchor);

        await popupService.ShowPopupAsync<CredentialsRequiredPopupViewModel>(
            page: anchor,
            options: new PopupOptions
            {
                // The whole point of the guard: tapping the scrim must not let the user past.
                CanBeDismissedByTappingOutsideOfPopup = false,
            },
            cancellationToken: cancellationToken);
    }

    private async Task<bool> ShowAlertPopupAsync(
        string title,
        string message,
        IEnumerable<ServerModel>? servers,
        bool showCancel,
        CancellationToken cancellationToken)
    {
        var queryAttributes = new Dictionary<string, object>
        {
            [nameof(GeneralAlertPopupViewModel.Title)] = title,
            [nameof(GeneralAlertPopupViewModel.Message)] = message,
            [nameof(GeneralAlertPopupViewModel.Servers)] = servers?.ToObservableCollection() ?? [],
            [nameof(GeneralAlertPopupViewModel.ShowCancel)] = showCancel,
        };

        var result = await popupService.ShowPopupAsync<GeneralAlertPopupViewModel, bool>(
            shell: Shell.Current,
            shellParameters: queryAttributes,
            options: new PopupOptions
            {
                CanBeDismissedByTappingOutsideOfPopup = false,
                PageOverlayColor = Colors.Transparent,
            },
            cancellationToken: cancellationToken);

        return result is { WasDismissedByTappingOutsideOfPopup: false } && result.Result;
    }
}
