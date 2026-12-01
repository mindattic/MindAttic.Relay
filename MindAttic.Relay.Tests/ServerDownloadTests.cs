using System.Security.Cryptography;
using MindAttic.Relay.Cli.Server;
using NUnit.Framework;

namespace MindAttic.Relay.Tests;

public class ServerDownloadTests
{
    private string _file = null!;

    [SetUp]
    public void SetUp()
    {
        _file = Path.Combine(TestContext.CurrentContext.WorkDirectory, $"download-{Guid.NewGuid():N}.zip");
        File.WriteAllBytes(_file, [1, 2, 3, 4]);
    }

    [TearDown]
    public void TearDown()
    {
        if (File.Exists(_file))
        {
            File.Delete(_file);
        }
    }

    [Test]
    public void A_tampered_download_is_refused_and_deleted()
    {
        var pinned = Convert.ToHexStringLower(SHA256.HashData(new byte[] { 9, 9, 9 }));

        Assert.ThrowsAsync<InvalidDataException>(() => ServerDownload.VerifyAsync(_file, pinned));
        Assert.That(File.Exists(_file), Is.False);
    }

    [Test]
    public void A_download_matching_the_pin_is_kept()
    {
        var pinned = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(_file)));

        Assert.DoesNotThrowAsync(() => ServerDownload.VerifyAsync(_file, pinned));
        Assert.That(File.Exists(_file), Is.True);
    }

    [Test]
    public void The_embedded_pin_names_a_version_and_a_sha256()
    {
        var pin = ServerPin.Load();

        Assert.That(pin.Version, Is.Not.Empty);
        Assert.That(pin.Sha256, Has.Length.EqualTo(64));
        Assert.That(pin.Url, Does.Contain(pin.Version));
    }
}
