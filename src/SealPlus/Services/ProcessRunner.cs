using System.Diagnostics;
using System.IO;
using System.Text;

namespace SealPlus.Services;

public sealed record ProcessResult(int ExitCode, string StandardOutput, string StandardError, bool Cancelled);

public static class ProcessRunner
{
    public static async Task<ProcessResult> RunAsync(
        string executable,
        IReadOnlyList<string> arguments,
        Action<string>? onStdOut = null,
        Action<string>? onStdErr = null,
        CancellationToken cancellationToken = default)
    {
        var psi = new ProcessStartInfo
        {
            FileName = executable,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = new UTF8Encoding(false),
            StandardErrorEncoding = new UTF8Encoding(false),
            WorkingDirectory = Path.GetDirectoryName(executable) ?? Environment.CurrentDirectory
        };

        foreach (var arg in arguments) psi.ArgumentList.Add(arg);

        using var process = new Process { StartInfo = psi };
        var stdout = new StringBuilder();
        var stderr = new StringBuilder();

        if (!process.Start())
            throw new InvalidOperationException($"Could not start process: {executable}");

        using var registration = cancellationToken.Register(() =>
        {
            try
            {
                if (!process.HasExited) process.Kill(entireProcessTree: true);
            }
            catch
            {
                // Process may have already exited.
            }
        });

        var outTask = PumpAsync(process.StandardOutput, stdout, onStdOut, cancellationToken);
        var errTask = PumpAsync(process.StandardError, stderr, onStdErr, cancellationToken);

        await Task.WhenAll(outTask, errTask).ConfigureAwait(false);
        await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);

        return new ProcessResult(process.ExitCode, stdout.ToString(), stderr.ToString(), cancellationToken.IsCancellationRequested);
    }

    private static async Task PumpAsync(StreamReader reader, StringBuilder sink, Action<string>? onLine, CancellationToken ct)
    {
        try
        {
            while (await reader.ReadLineAsync(ct).ConfigureAwait(false) is { } line)
            {
                sink.AppendLine(line);
                onLine?.Invoke(line);
            }
        }
        catch (OperationCanceledException)
        {
            // Expected when the user cancels.
        }
        catch (ObjectDisposedException)
        {
        }
    }
}
