using System.Security.Cryptography;

namespace Nullref.CredentialVault.Infrastructure.Tests;

public class DocumentEncryptionTests : IDisposable
{
    private static readonly string s_key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    private readonly string _root = Path.Combine(Path.GetTempPath(), "cv-enc-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
    }

    private EncryptedDocumentStore Store(string key) => new(new DiskDocumentStore(new DocumentStoreSettings { RootPath = _root }), new DocumentEncryptionSettings { EncryptionKey = key });

    [Fact]
    public async Task ASavedFile_IsEncryptedOnDisk_AndReadsBackAsItWas()
    {
        var store = Store(s_key);
        var plain = "a TB test result"u8.ToArray();

        var key = await store.Save(Guid.NewGuid(), ".pdf", plain);

        var onDisk = await File.ReadAllBytesAsync(Path.Combine(_root, key));
        Assert.True(DocumentCrypto.IsEncrypted(onDisk));
        Assert.False(onDisk.AsSpan().IndexOf(plain) >= 0);
        Assert.Equal(plain, await store.Read(key));
    }

    [Fact]
    public async Task TwoSavesOfTheSameBytes_LookDifferentOnDisk()
    {
        var store = Store(s_key);
        var a = await store.Save(Guid.NewGuid(), ".pdf", [1, 2, 3]);
        var b = await store.Save(Guid.NewGuid(), ".pdf", [1, 2, 3]);

        Assert.NotEqual(await File.ReadAllBytesAsync(Path.Combine(_root, a)), await File.ReadAllBytesAsync(Path.Combine(_root, b)));
    }

    [Fact]
    public async Task ATamperedFile_IsRefused_AndSoIsTheWrongKey()
    {
        var store = Store(s_key);
        var key = await store.Save(Guid.NewGuid(), ".pdf", [9, 9, 9, 9]);
        var path = Path.Combine(_root, key);

        var other = Store(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
        await Assert.ThrowsAnyAsync<CryptographicException>(() => other.Read(key));

        var bytes = await File.ReadAllBytesAsync(path);
        bytes[^1] ^= 0xFF;
        await File.WriteAllBytesAsync(path, bytes);
        await Assert.ThrowsAnyAsync<CryptographicException>(() => store.Read(key));
    }

    [Fact]
    public async Task AFileStoredBeforeEncryption_StillReads_AndEncryptExistingBringsItIn()
    {
        var plain = Store("");
        var key = await plain.Save(Guid.NewGuid(), ".pdf", [5, 6, 7]);
        var store = Store(s_key);

        Assert.Equal(new byte[] { 5, 6, 7 }, await store.Read(key));
        Assert.True(await store.EncryptExisting(key));
        Assert.True(DocumentCrypto.IsEncrypted(await File.ReadAllBytesAsync(Path.Combine(_root, key))));
        Assert.False(await store.EncryptExisting(key));
        Assert.Equal(new byte[] { 5, 6, 7 }, await store.Read(key));
    }

    [Fact]
    public void WithNoKey_BytesPassThrough()
        => Assert.False(Store("").Encrypts);

    [Fact]
    public void AMalformedKey_IsRefusedAtStartUp()
    {
        Assert.Throws<InvalidOperationException>(() => Store("not base64!"));
        Assert.Throws<InvalidOperationException>(() => Store(Convert.ToBase64String(new byte[16])));
    }
}
