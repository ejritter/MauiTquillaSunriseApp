namespace MauiTquillaSunrise.Pages;

/// <summary>
/// Hosts the always-visible left navigation bar and the two content pages.
/// </summary>
/// <remarks>
/// <para>
/// The nav bar activates a page by draining its <c>Content</c> and re-parenting that view into
/// its own content area, which has two consequences the pages are built around: page lifecycle
/// events such as <c>OnAppearing</c> never fire (each page raises its own work from a
/// <c>Loaded</c> behaviour on its root layout), and the hosted view is only drained once, so the
/// page factories below must hand back the same injected instance every time.
/// </para>
/// </remarks>
public partial class LeftNavHostPage : MauiLeftSideNavBarPage
{
    private const string UserInfoLabel = "User Info";
    private const string ServersLabel = "Servers";
    private const double NavIconSize = 20;

    private readonly ICredentialService _credentialService;
    private readonly IDialogService _dialogService;

    public LeftNavHostPage(
        UserInfoPage userInfoPage,
        ServersPage serversPage,
        ServersViewModel serversViewModel,
        ICredentialService credentialService,
        IDialogService dialogService)
    {
        _credentialService = credentialService;
        _dialogService = dialogService;

        InitializeComponent();

        NavigatingAsync = GuardNavigationAsync;

        var iconColor = ResolveColor("TquillaGold", Colors.Gold);

        AddNavItem(
            UserInfoLabel,
            FluentIcons.Create(FluentIconsRegular.PersonKey24, iconColor, NavIconSize),
            () => userInfoPage,
            isDefault: true);

        AddNavItem(
            ServersLabel,
            FluentIcons.Create(FluentIconsRegular.Server24, iconColor, NavIconSize),
            () =>
            {
                // The factory runs on every activation; EnsureLoaded is a no-op after the first.
                // This is what kicks off the initial load — see the remarks on EnsureLoaded for
                // why a Loaded behaviour on the page cannot do it.
                serversViewModel.EnsureLoaded();
                return serversPage;
            });
    }

    /// <summary>
    /// Blocks any attempt to leave the User Info page until both credentials exist, showing a
    /// popup that cannot be dismissed by tapping outside it.
    /// </summary>
    private async Task<bool> GuardNavigationAsync(string fromLabel, string toLabel)
    {
        if (!string.Equals(fromLabel, UserInfoLabel, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (_credentialService.IsComplete)
        {
            return true;
        }

        await _dialogService.ShowCredentialsRequiredAsync(this);
        return false;
    }

    private static Color ResolveColor(string key, Color fallback)
    {
        if (Application.Current?.Resources.TryGetValue(key, out var value) == true && value is Color color)
        {
            return color;
        }

        return fallback;
    }
}
