using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace MindAttic.Relay.Cli.Server;

/// <summary>The machine's own certificate authority and the loopback server certificate it signs for nats-server's TLS.</summary>
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
internal static class LocalCa
{
    public static string CaCert => Path.Combine(RelayPaths.Pki, "ca.pem");
    public static string CaKey => Path.Combine(RelayPaths.Pki, "ca-key.pem");
    public static string ServerCert => Path.Combine(RelayPaths.Pki, "server.pem");
    public static string ServerKey => Path.Combine(RelayPaths.Pki, "server-key.pem");

    private const int CaYears = 10;
    private const int ServerYears = 2;
    private const int RenewDaysBeforeExpiry = 30;

    /// <summary>Creates the CA and server certificate when missing; reissues the server certificate when it's close to expiry. Returns true when anything was written.</summary>
    public static bool Ensure()
    {
        var changed = false;
        if (!File.Exists(CaCert) || !File.Exists(CaKey) || ExpiresSoon(CaCert))
        {
            CreateCa();
            changed = true;
        }
        if (changed || !File.Exists(ServerCert) || !File.Exists(ServerKey) || ExpiresSoon(ServerCert))
        {
            CreateServerCert();
            changed = true;
        }
        return changed;
    }

    private static bool ExpiresSoon(string pemPath)
    {
        using var cert = X509Certificate2.CreateFromPem(File.ReadAllText(pemPath));
        return cert.NotAfter.ToUniversalTime() <= DateTime.UtcNow.AddDays(RenewDaysBeforeExpiry);
    }

    private static void CreateCa()
    {
        var now = DateTimeOffset.UtcNow;
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest($"CN=MindAttic Relay Local CA ({Environment.MachineName})", key, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, true, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
        request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, false));
        using var ca = request.CreateSelfSigned(now.AddMinutes(-5), now.AddYears(CaYears));

        SecretStore.Write(CaKey, key.ExportPkcs8PrivateKeyPem());
        SecretStore.Write(CaCert, ca.ExportCertificatePem());
    }

    private static void CreateServerCert()
    {
        using var ca = X509Certificate2.CreateFromPemFile(CaCert, CaKey);
        var now = DateTimeOffset.UtcNow;
        var notAfter = now.AddYears(ServerYears);
        if (notAfter > ca.NotAfter)
        {
            notAfter = ca.NotAfter;
        }

        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.1")], false));
        var san = new SubjectAlternativeNameBuilder();
        san.AddDnsName("localhost");
        san.AddIpAddress(IPAddress.Loopback);
        san.AddIpAddress(IPAddress.IPv6Loopback);
        request.CertificateExtensions.Add(san.Build());
        request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, false));
        request.CertificateExtensions.Add(X509AuthorityKeyIdentifierExtension.CreateFromCertificate(ca, true, false));

        var serial = RandomNumberGenerator.GetBytes(16);
        serial[0] &= 0x7F;
        using var cert = request.Create(ca, now.AddMinutes(-5), notAfter, serial);

        SecretStore.Write(ServerKey, key.ExportPkcs8PrivateKeyPem());
        SecretStore.Write(ServerCert, cert.ExportCertificatePem());
    }
}
