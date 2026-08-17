namespace MauiTquillaSunrise.ViewModel;

/// <summary>
/// Credential entry. Both values live only in memory for the lifetime of the app; the left-nav
/// guard blocks navigation away until each has been committed.
/// </summary>
public sealed partial class UserInfoViewModel : ObservableObject
{
    private readonly ICredentialService _credentialService;
    private readonly IDialogService _dialogService;

    public UserInfoViewModel(ICredentialService credentialService, IDialogService dialogService)
    {
        _credentialService = credentialService;
        _dialogService = dialogService;

        UserNameText = _credentialService.UserName;
        PasswordText = _credentialService.Password;

        // Masked by default — these are credentials.
        IsUsernameHidden = true;
        IsPasswordHidden = true;
    }

    public string Title
    {
        get
        {
            return "User Info";
        }
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddUsernameCommand))]
    public partial string UserNameText { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddPasswordCommand))]
    public partial string PasswordText { get; set; }

    /// <summary>
    /// True when the username is masked. Bound straight to <c>Entry.IsPassword</c>; the previous
    /// properties were named <c>IsUsernameShowing</c> yet fed the same binding, so their names
    /// said the opposite of what they did.
    /// </summary>
    [ObservableProperty]
    public partial bool IsUsernameHidden { get; set; }

    /// <inheritdoc cref="IsUsernameHidden"/>
    [ObservableProperty]
    public partial bool IsPasswordHidden { get; set; }

    [ObservableProperty]
    public partial bool IsUserNameCommitted { get; private set; }

    [ObservableProperty]
    public partial bool IsPasswordCommitted { get; private set; }

    /// <summary>Drives the "ready to continue" banner on the page.</summary>
    public bool HasCompleteCredentials
    {
        get
        {
            return _credentialService.IsComplete;
        }
    }

    private bool CanAddUsername()
    {
        return !string.IsNullOrWhiteSpace(UserNameText);
    }

    private bool CanAddPassword()
    {
        return !string.IsNullOrWhiteSpace(PasswordText);
    }

    [RelayCommand(CanExecute = nameof(CanAddUsername))]
    private async Task AddUsernameAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(UserNameText))
        {
            await _dialogService.AlertAsync(
                "Adding Username",
                "Please provide a username.",
                cancellationToken: cancellationToken);

            UserNameText = _credentialService.UserName;
            return;
        }

        _credentialService.SetUserName(UserNameText.Trim());
        IsUserNameCommitted = true;
        IsUsernameHidden = true;
        OnPropertyChanged(nameof(HasCompleteCredentials));
    }

    [RelayCommand(CanExecute = nameof(CanAddPassword))]
    private async Task AddPasswordAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(PasswordText))
        {
            await _dialogService.AlertAsync(
                "Adding Password",
                "Please provide a password.",
                cancellationToken: cancellationToken);

            PasswordText = _credentialService.Password;
            return;
        }

        _credentialService.SetPassword(PasswordText);
        IsPasswordCommitted = true;
        IsPasswordHidden = true;
        OnPropertyChanged(nameof(HasCompleteCredentials));
    }

    [RelayCommand]
    private void ToggleUsernameVisibility()
    {
        IsUsernameHidden = !IsUsernameHidden;
    }

    [RelayCommand]
    private void TogglePasswordVisibility()
    {
        IsPasswordHidden = !IsPasswordHidden;
    }
}
