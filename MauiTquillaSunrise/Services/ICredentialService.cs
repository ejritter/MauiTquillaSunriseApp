namespace MauiTquillaSunrise.Services;

/// <summary>
/// Holds the credentials entered on the User Info page for the lifetime of the app.
/// Nothing is persisted — closing the app discards them, as documented in the README.
/// </summary>
/// <remarks>
/// This is what the left-nav guard queries to decide whether the user may leave the
/// User Info page, so it is shared by both page ViewModels.
/// </remarks>
public interface ICredentialService
{
    UserModel User { get; }

    string UserName { get; }

    string Password { get; }

    /// <summary>True once both a username and a password have been supplied.</summary>
    bool IsComplete { get; }

    event EventHandler? CredentialsChanged;

    void SetUserName(string? userName);

    void SetPassword(string? password);
}
