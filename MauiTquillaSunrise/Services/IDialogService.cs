namespace MauiTquillaSunrise.Services;

/// <summary>
/// Wraps <c>CommunityToolkit.Maui</c>'s <see cref="IPopupService"/> so ViewModels never touch
/// <c>Shell.Current</c> or <c>PopupOptions</c> directly.
/// </summary>
public interface IDialogService
{
    /// <summary>
    /// Shows a modal confirmation listing <paramref name="servers"/> and waits for the answer.
    /// </summary>
    /// <returns>True when the user confirmed, false when they cancelled or dismissed.</returns>
    Task<bool> ConfirmAsync(
        string title,
        string message,
        IEnumerable<ServerModel>? servers = null,
        CancellationToken cancellationToken = default);

    /// <summary>Shows a modal, acknowledge-only message.</summary>
    Task AlertAsync(
        string title,
        string message,
        IEnumerable<ServerModel>? servers = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Shows the non-dismissible prompt used by the left-nav guard when the user tries to leave
    /// the User Info page without supplying both credentials.
    /// </summary>
    Task ShowCredentialsRequiredAsync(Page anchor, CancellationToken cancellationToken = default);
}
