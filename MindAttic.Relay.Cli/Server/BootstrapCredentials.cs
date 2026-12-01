using NATS.Jwt;
using NATS.NKeys;

namespace MindAttic.Relay.Cli.Server;

/// <summary>
/// The bootstrap NATS decentralized-auth chain: an operator, the system account, the MindAttic account (JetStream on)
/// and a relay-admin user in it. Seeds and the relay-admin .creds live under <see cref="RelayPaths.Secrets"/>.
/// </summary>
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
internal static class BootstrapCredentials
{
    public const string OperatorName = "MindAttic";
    public const string SystemAccountName = "SYS";
    public const string AccountName = "MindAttic";
    public const string AdminUserName = "relay-admin";

    public static string AdminCreds => Path.Combine(RelayPaths.Creds, AdminUserName + ".creds");

    /// <summary>What nats-server's config needs: the operator JWT and each account's public key and JWT.</summary>
    public sealed record Chain(string OperatorJwt, string SystemAccountKey, string SystemAccountJwt, string AccountKey, string AccountJwt);

    /// <summary>Creates whatever is missing and reuses the rest; a new key re-signs every JWT that depends on it.</summary>
    public static (Chain Chain, bool Changed) Ensure()
    {
        var changed = false;

        using var op = LoadOrCreateKey("operator", PrefixByte.Operator, ref changed);
        using var sys = LoadOrCreateKey("account-sys", PrefixByte.Account, ref changed);
        using var account = LoadOrCreateKey("account-mindattic", PrefixByte.Account, ref changed);
        var keysChanged = changed;

        var operatorJwt = LoadOrSign("operator.jwt", keysChanged, ref changed, () =>
        {
            var claims = NatsJwt.NewOperatorClaims(op.GetPublicKey());
            claims.Name = OperatorName;
            claims.Operator.SystemAccount = sys.GetPublicKey();
            return NatsJwt.EncodeOperatorClaims(claims, op);
        });

        var sysJwt = LoadOrSign("account-sys.jwt", keysChanged, ref changed, () =>
        {
            var claims = NatsJwt.NewAccountClaims(sys.GetPublicKey());
            claims.Name = SystemAccountName;
            return NatsJwt.EncodeAccountClaims(claims, op);
        });

        var accountJwt = LoadOrSign("account-mindattic.jwt", keysChanged, ref changed, () =>
        {
            var claims = NatsJwt.NewAccountClaims(account.GetPublicKey());
            claims.Name = AccountName;
            claims.Account.Limits.MemoryStorage = -1;
            claims.Account.Limits.DiskStorage = -1;
            claims.Account.Limits.Streams = -1;
            claims.Account.Limits.Consumer = -1;
            return NatsJwt.EncodeAccountClaims(claims, op);
        });

        if (keysChanged || !File.Exists(AdminCreds))
        {
            using var user = KeyPair.CreatePair(PrefixByte.User);
            var claims = NatsJwt.NewUserClaims(user.GetPublicKey());
            claims.Name = AdminUserName;
            var userJwt = NatsJwt.EncodeUserClaims(claims, account);
            SecretStore.Write(AdminCreds, NatsJwt.FormatUserConfig(userJwt, user.GetSeed()));
            changed = true;
        }

        return (new Chain(operatorJwt, sys.GetPublicKey(), sysJwt, account.GetPublicKey(), accountJwt), changed);
    }

    private static KeyPair LoadOrCreateKey(string name, PrefixByte prefix, ref bool changed)
    {
        var path = Path.Combine(RelayPaths.NKeys, name + ".nk");
        if (File.Exists(path))
        {
            return KeyPair.FromSeed(File.ReadAllText(path).Trim());
        }
        var pair = KeyPair.CreatePair(prefix);
        SecretStore.Write(path, pair.GetSeed());
        changed = true;
        return pair;
    }

    private static string LoadOrSign(string fileName, bool resign, ref bool changed, Func<string> sign)
    {
        var path = Path.Combine(RelayPaths.NKeys, fileName);
        if (!resign && File.Exists(path))
        {
            return File.ReadAllText(path).Trim();
        }
        var token = sign();
        SecretStore.Write(path, token);
        changed = true;
        return token;
    }
}
