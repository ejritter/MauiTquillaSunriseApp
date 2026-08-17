namespace MauiTquillaSunrise;

/// <summary>
/// Single-item Shell hosting the left-nav page. Shell is kept purely so
/// <c>Shell.Current</c> stays available as the popup anchor; its own navigation is unused.
/// </summary>
public class AppShell : Shell
{
    public AppShell(LeftNavHostPage leftNavHostPage)
    {
        FlyoutBehavior = FlyoutBehavior.Disabled;
        Items.Add(leftNavHostPage);
    }
}
