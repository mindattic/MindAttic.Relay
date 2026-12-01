using System.Diagnostics;
using NUnit.Framework;

namespace MindAttic.Relay.Tests;

public class CliSmokeTests
{
    [Test]
    public void Help_runs_and_exits_zero()
    {
        var assembly = typeof(Program).Assembly.Location;
        var psi = new ProcessStartInfo("dotnet", $"\"{assembly}\" --help")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };

        using var process = Process.Start(psi)!;
        var stdout = process.StandardOutput.ReadToEnd();
        process.WaitForExit();

        Assert.That(process.ExitCode, Is.EqualTo(0));
        Assert.That(stdout, Does.Contain("relay"));
    }
}
