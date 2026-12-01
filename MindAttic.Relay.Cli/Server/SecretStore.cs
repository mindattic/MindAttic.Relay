using System.Security.AccessControl;
using System.Security.Principal;

namespace MindAttic.Relay.Cli.Server;

/// <summary>The secrets folder, locked to SYSTEM (the service account) and Administrators.</summary>
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
internal static class SecretStore
{
    /// <summary>Creates <see cref="RelayPaths.Secrets"/> and its subfolders, and (re)applies the locked-down ACL.</summary>
    public static void EnsureFolders()
    {
        var security = new DirectorySecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        foreach (var sid in new[] { WellKnownSidType.LocalSystemSid, WellKnownSidType.BuiltinAdministratorsSid })
        {
            security.AddAccessRule(new FileSystemAccessRule(
                new SecurityIdentifier(sid, null),
                FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                PropagationFlags.None,
                AccessControlType.Allow));
        }

        var secrets = new DirectoryInfo(RelayPaths.Secrets);
        if (!secrets.Exists)
        {
            secrets.Create(security);
        }
        else
        {
            secrets.SetAccessControl(security);
        }
        Directory.CreateDirectory(RelayPaths.Pki);
        Directory.CreateDirectory(RelayPaths.NKeys);
        Directory.CreateDirectory(RelayPaths.Creds);
    }

    /// <summary>Writes <paramref name="contents"/> via a temp file so a crash never leaves a half-written secret.</summary>
    public static void Write(string path, string contents)
    {
        var partial = path + ".partial";
        File.WriteAllText(partial, contents);
        File.Move(partial, path, overwrite: true);
    }
}
