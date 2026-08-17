namespace MauiTquillaSunrise.ViewModel;

/// <summary>
/// Backs the non-dismissible popup the left-nav guard shows when the user tries to leave the
/// User Info page before supplying both a username and a password.
/// </summary>
public sealed partial class CredentialsRequiredPopupViewModel(IPopupService popupService) : ObservableObject
{
    public string Title
    {
        get
        {
            return "Credentials Required";
        }
    }

    public string Message
    {
        get
        {
            return "Enter a username and a password before moving on. "
                 + "Every server credential is written using them, so they must be set first.";
        }
    }

    [RelayCommand]
    private async Task OkayClickedAsync()
    {
        await popupService.ClosePopupAsync(page: Shell.Current);
    }
}
