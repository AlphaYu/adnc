using System.Diagnostics;
using System.Reflection;

namespace Adnc.Infra.Redis.IntegrationTests;

public sealed class DistributedLockerFaultTests
{
    [Theory]
    [InlineData("sync")]
    [InlineData("async")]
    public async Task Renewal_failure_does_not_crash_and_retries_until_ownership_is_lost(string mode)
    {
        await RunProbe($"{mode} logger", "Recovered after one failure");
    }

    [Theory]
    [InlineData("sync")]
    [InlineData("async")]
    public async Task Prolonged_disconnect_stops_renewal_after_lease_expires(string mode)
    {
        await RunProbe($"{mode} unavailable", "Stopped after the lease expired.");
    }

    [Theory]
    [InlineData("sync")]
    [InlineData("async")]
    public async Task Slow_renewal_does_not_run_overlapping_callbacks(string mode)
    {
        await RunProbe($"{mode} slow", "Overlapping renewal was avoided.");
    }

    private static async Task RunProbe(string mode, string expectedOutput)
    {
        var testAssembly = Assembly.GetExecutingAssembly().Location;
        var probeAssembly = typeof(FailingDatabase).Assembly.Location;
        var startInfo = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        startInfo.ArgumentList.Add("exec");
        startInfo.ArgumentList.Add("--runtimeconfig");
        startInfo.ArgumentList.Add(Path.ChangeExtension(testAssembly, ".runtimeconfig.json"));
        startInfo.ArgumentList.Add("--depsfile");
        startInfo.ArgumentList.Add(Path.ChangeExtension(testAssembly, ".deps.json"));
        startInfo.ArgumentList.Add(probeAssembly);
        foreach (var argument in mode.Split(' '))
        {
            startInfo.ArgumentList.Add(argument);
        }
        startInfo.Environment["DOTNET_DbgEnableMiniDump"] = "0";
        using var process = Process.Start(startInfo)!;
        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill();
                await process.WaitForExitAsync();
            }
        }
        var output = await outputTask;
        var errors = await errorTask;
        Assert.True(process.ExitCode == 0, $"Probe exited with {process.ExitCode}.\n{output}\n{errors}");
        Assert.Contains(expectedOutput, output);
    }
}
