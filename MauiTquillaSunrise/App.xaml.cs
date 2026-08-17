namespace MauiTquillaSunrise;

public partial class App : Application
{
    private readonly IServiceProvider _services;

    public App(IServiceProvider services)
    {
        _services = services;
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // The Shell is resolved here rather than injected into the constructor on purpose.
        // Constructor parameters are built before the body runs, so taking AppShell directly
        // would inflate every page's XAML before InitializeComponent() had merged Colors.xaml
        // and Styles.xaml into Application.Resources — and each StaticResource lookup in those
        // pages would fail. CreateWindow runs after the constructor, so the resources exist.
        var shell = _services.GetRequiredService<AppShell>();

        return new Window(shell)
        {
            Width = 900,
            Height = 1000,
            Title = "Maui T-Quilla Sunrise",
        };
    }
}
