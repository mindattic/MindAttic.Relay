using MindAttic.Relay.Cli.Commands;
using Spectre.Console.Cli;

// Box-drawing table borders need UTF-8 on a Windows console.
Console.OutputEncoding = System.Text.Encoding.UTF8;

var app = new CommandApp();
app.Configure(config =>
{
    config.SetApplicationName("relay");
    config.PropagateExceptions();
    // An option a command doesn't declare is a CommandParseException naming it, not a silent no-op.
    config.UseStrictParsing();
    config.AddCommand<InstallCommand>("install")
        .WithDescription("Download the pinned nats-server, verify its SHA-256, generate its TLS and credentials config and install it as an auto-start Windows service.");
});

try
{
    return app.Run(args);
}
catch (Exception ex) when (ex is CommandParseException or CommandRuntimeException)
{
    Spectre.Console.AnsiConsole.MarkupLine($"[red]{Spectre.Console.Markup.Escape(ex.Message)}[/]");
    return 2;
}
