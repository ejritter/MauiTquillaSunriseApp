namespace MauiTquillaSunrise.Services;

/// <inheritdoc cref="ICredentialService"/>
public sealed class CredentialService : ICredentialService
{
    public UserModel User { get; } = new();

    public string UserName
    {
        get
        {
            return User.UserName ?? string.Empty;
        }
    }

    public string Password
    {
        get
        {
            return User.Password ?? string.Empty;
        }
    }

    public bool IsComplete
    {
        get
        {
            return Utilities.IsUserInitialized(User);
        }
    }

    public event EventHandler? CredentialsChanged;

    public void SetUserName(string? userName)
    {
        User.UserName = userName ?? string.Empty;
        CredentialsChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetPassword(string? password)
    {
        User.Password = password ?? string.Empty;
        CredentialsChanged?.Invoke(this, EventArgs.Empty);
    }
}
