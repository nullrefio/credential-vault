using System.Security.Cryptography;

namespace Nullref.CredentialVault.Infrastructure;

/// <summary>Where the master key for encrypting stored files comes from. Section <c>Documents</c> in configuration.</summary>
public class DocumentEncryptionSettings
{
    /// <summary>A base64 string of 32 random bytes (<c>openssl rand -base64 32</c>). Empty means files are stored as they arrive, which is only for a developer machine.</summary>
    public string EncryptionKey { get; set; } = string.Empty;
}

/// <summary>
/// File encryption with AES-256-GCM. Each file gets its own random key; that key is itself encrypted ("wrapped") with the master key and stored at the front of
/// the file, so rotating the master key means re-wrapping 60 bytes a file, not re-encrypting the content.
/// Layout: <c>"CVE1"</c> | wrap nonce (12) | wrap tag (16) | wrapped file key (32) | nonce (12) | tag (16) | ciphertext.
/// </summary>
public static class DocumentCrypto
{
    private static readonly byte[] s_magic = "CVE1"u8.ToArray();
    private const int NonceSize = 12, TagSize = 16, KeySize = 32;
    private const int HeaderSize = 4 + NonceSize + TagSize + KeySize + NonceSize + TagSize;

    public static bool IsEncrypted(ReadOnlySpan<byte> data) => data.Length >= HeaderSize && data[..4].SequenceEqual(s_magic);

    public static byte[] ParseKey(string base64)
    {
        byte[] key;
        try { key = Convert.FromBase64String(base64); }
        catch (FormatException) { throw new InvalidOperationException("Documents:EncryptionKey is not valid base64."); }
        if (key.Length != KeySize) throw new InvalidOperationException("Documents:EncryptionKey must be 32 bytes (44 characters of base64).");
        return key;
    }

    public static byte[] Encrypt(byte[] plain, byte[] masterKey)
    {
        var fileKey = RandomNumberGenerator.GetBytes(KeySize);
        var wrapNonce = RandomNumberGenerator.GetBytes(NonceSize);
        var wrapTag = new byte[TagSize];
        var wrapped = new byte[KeySize];
        using (var wrap = new AesGcm(masterKey, TagSize))
            wrap.Encrypt(wrapNonce, fileKey, wrapped, wrapTag);

        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var tag = new byte[TagSize];
        var cipher = new byte[plain.Length];
        using (var aes = new AesGcm(fileKey, TagSize))
            aes.Encrypt(nonce, plain, cipher, tag);

        var result = new byte[HeaderSize + cipher.Length];
        var o = 0;
        void Put(byte[] part) { Buffer.BlockCopy(part, 0, result, o, part.Length); o += part.Length; }
        Put(s_magic); Put(wrapNonce); Put(wrapTag); Put(wrapped); Put(nonce); Put(tag); Put(cipher);
        CryptographicOperations.ZeroMemory(fileKey);
        return result;
    }

    /// <summary>The plain bytes. A file without the header was stored before encryption was switched on and is returned as it is. A tampered or wrongly keyed file throws.</summary>
    public static byte[] Decrypt(byte[] data, byte[] masterKey)
    {
        if (!IsEncrypted(data)) return data;

        var o = 4;
        byte[] Take(int n) { var part = data.AsSpan(o, n).ToArray(); o += n; return part; }
        var wrapNonce = Take(NonceSize); var wrapTag = Take(TagSize); var wrapped = Take(KeySize); var nonce = Take(NonceSize); var tag = Take(TagSize);
        var cipher = data.AsSpan(o).ToArray();

        var fileKey = new byte[KeySize];
        using (var wrap = new AesGcm(masterKey, TagSize))
            wrap.Decrypt(wrapNonce, wrapped, wrapTag, fileKey);

        var plain = new byte[cipher.Length];
        using (var aes = new AesGcm(fileKey, TagSize))
            aes.Decrypt(nonce, cipher, tag, plain);
        CryptographicOperations.ZeroMemory(fileKey);
        return plain;
    }
}

/// <summary>
/// Wraps a document store so every file is encrypted at rest. With no key configured it passes bytes straight through (a developer machine only).
/// Files saved before the key was set are still readable, and <see cref="EncryptExisting"/> brings them in line.
/// </summary>
public class EncryptedDocumentStore : IDocumentStore
{
    private readonly IDocumentStore _inner;
    private readonly byte[]? _key;

    public EncryptedDocumentStore(IDocumentStore inner, DocumentEncryptionSettings settings)
    {
        _inner = inner;
        _key = string.IsNullOrWhiteSpace(settings.EncryptionKey) ? null : DocumentCrypto.ParseKey(settings.EncryptionKey);
    }

    public bool Encrypts => _key is not null;

    public Task<string> Save(Guid clinicianId, string extension, byte[] content, CancellationToken cancellationToken = default)
        => _inner.Save(clinicianId, extension, _key is null ? content : DocumentCrypto.Encrypt(content, _key), cancellationToken);

    public async Task<byte[]?> Read(string key, CancellationToken cancellationToken = default)
    {
        var raw = await _inner.Read(key, cancellationToken);
        return raw is null || _key is null ? raw : DocumentCrypto.Decrypt(raw, _key);
    }

    public Task Replace(string key, byte[] content, CancellationToken cancellationToken = default)
        => _inner.Replace(key, _key is null ? content : DocumentCrypto.Encrypt(content, _key), cancellationToken);

    public Task Delete(string key, CancellationToken cancellationToken = default) => _inner.Delete(key, cancellationToken);

    /// <summary>Encrypts one file that was stored in the clear. Returns true when it changed it; a missing or already encrypted file is left alone.</summary>
    public async Task<bool> EncryptExisting(string key, CancellationToken cancellationToken = default)
    {
        if (_key is null) return false;
        var raw = await _inner.Read(key, cancellationToken);
        if (raw is null || DocumentCrypto.IsEncrypted(raw)) return false;
        await _inner.Replace(key, DocumentCrypto.Encrypt(raw, _key), cancellationToken);
        return true;
    }
}
