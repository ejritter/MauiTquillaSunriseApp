namespace MauiTquillaSunrise.Services;

/// <summary>
/// Default <see cref="ICmdKeyRunner"/>. Every read and write is awaited, so a slow
/// <c>cmdkey</c> call never blocks the caller's thread.
/// </summary>
public sealed class CmdKeyRunner : ICmdKeyRunner
{
    public async Task<string> RunAsync(string command, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(command);

        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
                UseShellExecute = false,
            },
        };

        process.Start();

        await process.StandardInput.WriteLineAsync(command.AsMemory(), cancellationToken).ConfigureAwait(false);
        await process.StandardInput.FlushAsync(cancellationToken).ConfigureAwait(false);
        process.StandardInput.Close();

        var output = await process.StandardOutput.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);

        return output;
    }
}
