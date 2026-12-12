using System.Diagnostics;
using WhenMusicArise.Application.Processes;
using WhenMusicArise.Infrastructure.Processes;

namespace WhenMusicArise.Infrastructure.Tests.Processes;

public sealed class SystemExternalProcessRunnerTests
{
    [Fact]
    public async Task RunAsync_captures_output_and_exit_code()
    {
        var request = OperatingSystem.IsWindows()
            ? new ExternalProcessRequest(
                "cmd.exe",
                ["/c", "echo hola-mundo"])
            : new ExternalProcessRequest(
                "/bin/sh",
                ["-c", "echo hola-mundo"]);

        var result = await new SystemExternalProcessRunner().RunAsync(request);

        Assert.Equal(0, result.ExitCode);
        Assert.False(result.WasCanceled);
        Assert.Contains("hola-mundo", result.StandardOutput, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RunAsync_cancellation_kills_process_and_reports_canceled()
    {
        var request = OperatingSystem.IsWindows()
            ? new ExternalProcessRequest(
                "cmd.exe",
                ["/c", "ping 127.0.0.1 -n 30 > nul"])
            : new ExternalProcessRequest(
                "/bin/sh",
                ["-c", "sleep 30"]);

        using var cancellation = new CancellationTokenSource(
            TimeSpan.FromMilliseconds(250));
        var stopwatch = Stopwatch.StartNew();

        var result = await new SystemExternalProcessRunner().RunAsync(
            request,
            cancellationToken: cancellation.Token);

        stopwatch.Stop();

        Assert.True(result.WasCanceled);
        Assert.True(
            stopwatch.Elapsed < TimeSpan.FromSeconds(10),
            $"La cancelación tardó demasiado: {stopwatch.Elapsed}.");
    }
}
