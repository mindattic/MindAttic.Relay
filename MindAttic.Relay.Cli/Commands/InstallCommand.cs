using MindAttic.Relay.Cli.Server;
using Spectre.Console;
using Spectre.Console.Cli;

namespace MindAttic.Relay.Cli.Commands;

/// <summary>relay install: the pinned, SHA-256-verified nats-server as an auto-start Windows service. Safe to re-run.</summary>
internal sealed class InstallCommand : AsyncCommand
{
    public override async Task<int> ExecuteAsync(CommandContext context)
    {
        if (!OperatingSystem.IsWindows())
        {
            AnsiConsole.MarkupLine("[red]relay install runs on Windows only.[/]");
            return 1;
        }
        if (!WindowsService.IsElevated())
        {
            AnsiConsole.MarkupLine("[red]relay install needs an elevated (Run as administrator) console: it writes to %ProgramData% and creates a Windows service.[/]");
            return 1;
        }

        var pin = ServerPin.Load();
        string exe;
        try
        {
            using var http = new HttpClient();
            http.DefaultRequestHeaders.UserAgent.ParseAdd("MindAttic.Relay");
            exe = await ServerDownload.EnsureServerAsync(pin, http);
        }
        catch (InvalidDataException ex)
        {
            AnsiConsole.MarkupLine($"[red]{Markup.Escape(ex.Message)}[/]");
            return 1;
        }
        AnsiConsole.MarkupLine($"nats-server {Markup.Escape(pin.Version)} (SHA-256 verified): {Markup.Escape(exe)}");

        Directory.CreateDirectory(RelayPaths.JetStream);
        var created = WindowsService.CreateOrUpdate(WindowsService.BinPath(exe));
        WindowsService.Start();
        AnsiConsole.MarkupLine(created
            ? $"[green]Installed and started the {WindowsService.Name} service (auto-start).[/]"
            : $"[green]The {WindowsService.Name} service was already installed; it is up to date and running.[/]");
        return 0;
    }
}
