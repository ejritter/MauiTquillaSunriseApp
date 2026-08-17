namespace MauiTquillaSunrise.Services;

/// <summary>
/// Runs a single command through <c>cmd.exe</c> and returns everything it wrote to stdout.
/// </summary>
public interface ICmdKeyRunner
{
    Task<string> RunAsync(string command, CancellationToken cancellationToken = default);
}
