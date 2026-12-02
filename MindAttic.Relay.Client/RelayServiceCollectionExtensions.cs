using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace MindAttic.Relay.Client;

/// <summary>Registers an app's relay connection.</summary>
public static class RelayServiceCollectionExtensions
{
    /// <summary>
    /// Registers one <see cref="RelayClient"/> for <paramref name="appName"/>, with its credential and the relay CA read
    /// from the Vault where <paramref name="configure"/> leaves them unset, and starts it connecting in the background
    /// the first time it is resolved. Resolving never blocks or throws while the relay is offline.
    /// </summary>
    public static IServiceCollection AddMindAtticRelay(
        this IServiceCollection services, string appName, Action<RelayOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(appName);

        services.TryAddSingleton(sp =>
        {
            var options = new RelayOptions { AppName = appName };
            configure?.Invoke(options);

            var loggerFactory = sp.GetService<ILoggerFactory>();
            var logger = loggerFactory?.CreateLogger<RelayClient>();
            RelayVaultCredentials.FillFromVault(options,
                ex => logger?.LogWarning(ex, "Relay credentials for {App} could not be read from the Vault", appName));

            var client = new RelayClient(options, loggerFactory);
            client.Start();
            return client;
        });
        services.TryAddSingleton<NATS.Client.Core.INatsConnection>(sp => sp.GetRequiredService<RelayClient>().Connection);
        return services;
    }
}
