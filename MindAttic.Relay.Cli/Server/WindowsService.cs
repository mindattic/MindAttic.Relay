using System.Diagnostics;
using System.Security.Principal;

namespace MindAttic.Relay.Cli.Server;

/// <summary>The Relay server's auto-start Windows service, driven through sc.exe.</summary>
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
internal static class WindowsService
{
    public const string Name = "MindAttic.Relay";
    public const string DisplayName = "MindAttic Relay (nats-server)";

    // sc.exe's "The specified service does not exist as an installed service."
    private const int ServiceDoesNotExist = 1060;

    public static bool IsElevated()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    /// <summary>The service's command line: nats-server running the generated Relay config.</summary>
    public static string BinPath(string exe) => $"\"{exe}\" -c \"{RelayPaths.ConfigFile}\"";

    public static bool Exists() => Sc("query", Name).ExitCode != ServiceDoesNotExist;

    public static bool IsRunning() => Sc("query", Name).Output.Contains("RUNNING", StringComparison.Ordinal);

    /// <summary>Creates the service, or points an existing one at <paramref name="binPath"/>; either way it starts automatically.</summary>
    public static bool CreateOrUpdate(string binPath)
    {
        var created = !Exists();
        var result = created
            ? Sc("create", Name, "binPath=", binPath, "start=", "auto", "DisplayName=", DisplayName)
            : Sc("config", Name, "binPath=", binPath, "start=", "auto", "DisplayName=", DisplayName);
        Check(result, created ? "create" : "configure");
        Check(Sc("description", Name, "MindAttic's message exchange: nats-server + JetStream, loopback only."), "describe");
        return created;
    }

    public static void Start()
    {
        if (!IsRunning())
        {
            Check(Sc("start", Name), "start");
        }
    }

    /// <summary>Stops the service if it's running (waiting up to <paramref name="timeout"/>), then starts it.</summary>
    public static void Restart(TimeSpan timeout)
    {
        if (IsRunning())
        {
            Check(Sc("stop", Name), "stop");
            var deadline = DateTime.UtcNow + timeout;
            while (!Sc("query", Name).Output.Contains("STOPPED", StringComparison.Ordinal))
            {
                if (DateTime.UtcNow > deadline)
                {
                    throw new InvalidOperationException($"The {Name} service didn't stop within {timeout.TotalSeconds:0} s.");
                }
                Thread.Sleep(250);
            }
        }
        Start();
    }

    private static void Check((int ExitCode, string Output) result, string verb)
    {
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"Couldn't {verb} the {Name} service (sc.exe exit {result.ExitCode}): {result.Output.Trim()}");
        }
    }

    private static (int ExitCode, string Output) Sc(params string[] args)
    {
        var psi = new ProcessStartInfo("sc.exe")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (var arg in args)
        {
            psi.ArgumentList.Add(arg);
        }
        using var process = Process.Start(psi)!;
        var stderr = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output + stderr.Result);
    }
}
