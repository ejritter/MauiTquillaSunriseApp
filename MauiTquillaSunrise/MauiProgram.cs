namespace MauiTquillaSunrise;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            // Also registers the Fluent icon fonts via UseFluentIcons().
            .UseMauiLeftSideNavBar()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

#if DEBUG
        builder.Logging.AddDebug();
#endif

        // Services
        builder.Services.AddSingleton<ICmdKeyRunner, CmdKeyRunner>();
        builder.Services.AddSingleton<ICredentialService, CredentialService>();
        builder.Services.AddSingleton<IServerService, ServerService>();
        builder.Services.AddSingleton<IDialogService, DialogService>();

        // ViewModels
        builder.Services.AddSingleton<UserInfoViewModel>();
        builder.Services.AddSingleton<ServersViewModel>();

        // Pages. These must be singletons: the nav host calls each page factory on every
        // activation while caching the drained content, so a transient page would hand back a
        // fresh, empty instance on the second visit.
        builder.Services.AddSingleton<UserInfoPage>();
        builder.Services.AddSingleton<ServersPage>();
        builder.Services.AddSingleton<LeftNavHostPage>();

        builder.Services.AddSingleton<AppShell>();
        builder.Services.AddSingleton<App>();

        // Popups
        builder.Services.AddTransientPopup<GeneralAlertPopup, GeneralAlertPopupViewModel>();
        builder.Services.AddTransientPopup<CredentialsRequiredPopup, CredentialsRequiredPopupViewModel>();

        return builder.Build();
    }
}
