using MindAttic.Vault.Credentials;
using MindAttic.Vault.Paths;

namespace MindAttic.Relay.Client;

/// <summary>
/// Reads an app's relay credential and the relay CA from the Vault's <see cref="Bucket"/> bucket:
/// the key named after the app holds its .creds text, the key <see cref="CaKey"/> holds the CA PEM.
/// </summary>
/// <remarks>
/// This layout is the one <c>relay creds issue</c> (M.RLY-T69) is to write; until that lands nothing populates the
/// bucket, so apps pass <see cref="RelayOptions.Credentials"/> and <see cref="RelayOptions.CaCertificatePem"/> directly.
/// </remarks>
public static class RelayVaultCredentials
{
    /// <summary>The Vault roaming bucket holding relay credentials.</summary>
    public const string Bucket = "Relay";

    /// <summary>The key of the relay CA certificate PEM.</summary>
    public const string CaKey = "ca";

    /// <summary>The store at the relay bucket.</summary>
    public static CredentialStore OpenStore() => new(VaultPaths.RoamingBucket(Bucket));

    /// <summary>Fills unset credentials from the relay bucket (see <see cref="Fill"/>). Never throws.</summary>
    public static void FillFromVault(RelayOptions options, Action<Exception>? onError = null)
    {
        try
        {
            Fill(options, OpenStore(), onError);
        }
        catch (Exception ex)
        {
            onError?.Invoke(ex);
        }
    }

    /// <summary>
    /// Fills <see cref="RelayOptions.Credentials"/> and <see cref="RelayOptions.CaCertificatePem"/> from
    /// <paramref name="store"/> where they are unset. Never throws: an unreadable Vault leaves them unset.
    /// </summary>
    public static void Fill(RelayOptions options, ICredentialStore store, Action<Exception>? onError = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(options.Credentials) && !string.IsNullOrWhiteSpace(options.AppName))
                options.Credentials = store.GetKey(options.AppName);
            if (string.IsNullOrWhiteSpace(options.CaCertificatePem))
                options.CaCertificatePem = store.GetKey(CaKey);
        }
        catch (Exception ex)
        {
            onError?.Invoke(ex);
        }
    }
}
