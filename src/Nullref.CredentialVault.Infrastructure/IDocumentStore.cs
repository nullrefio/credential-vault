namespace Nullref.CredentialVault.Infrastructure;

/// <summary>
/// Where uploaded credential files live. Never PostgreSQL (D6); the POC implementation is the local disk,
/// and S3 is a later swap behind this interface.
/// </summary>
public interface IDocumentStore
{
    /// <summary>Stores <paramref name="content"/> and returns the opaque key to keep in <c>credential_document.storage_key</c>.</summary>
    Task<string> Save(Guid clinicianId, string extension, byte[] content, CancellationToken cancellationToken = default);

    /// <summary>The bytes for <paramref name="key"/>, or null when the file is missing.</summary>
    Task<byte[]?> Read(string key, CancellationToken cancellationToken = default);

    /// <summary>Replaces the bytes stored under an existing key (used to encrypt files that were saved before encryption was switched on).</summary>
    Task Replace(string key, byte[] content, CancellationToken cancellationToken = default);

    /// <summary>Removes the file. Missing is not an error.</summary>
    Task Delete(string key, CancellationToken cancellationToken = default);
}

/// <summary>
/// Disk implementation. Keys are <c>{clinicianId:N}/{guid:N}{ext}</c>; every key is resolved under the root and
/// rejected if it escapes it, so a key read back from the database can never walk out of the folder.
/// </summary>
public class DiskDocumentStore : IDocumentStore
{
    private readonly string _root;

    public DiskDocumentStore(DocumentStoreSettings settings)
    {
        var root = string.IsNullOrWhiteSpace(settings.RootPath) ? "documents" : settings.RootPath;
        _root = Path.GetFullPath(Path.IsPathRooted(root) ? root : Path.Combine(AppContext.BaseDirectory, root));
    }

    public async Task<string> Save(Guid clinicianId, string extension, byte[] content, CancellationToken cancellationToken = default)
    {
        var ext = SanitizeExtension(extension);
        var key = $"{clinicianId:N}/{Guid.NewGuid():N}{ext}";
        var path = Resolve(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, content, cancellationToken);
        return key;
    }

    public async Task<byte[]?> Read(string key, CancellationToken cancellationToken = default)
    {
        var path = Resolve(key);
        return File.Exists(path) ? await File.ReadAllBytesAsync(path, cancellationToken) : null;
    }

    public async Task Replace(string key, byte[] content, CancellationToken cancellationToken = default)
    {
        var path = Resolve(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, content, cancellationToken);
    }

    public Task Delete(string key, CancellationToken cancellationToken = default)
    {
        var path = Resolve(key);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    private string Resolve(string key)
    {
        var full = Path.GetFullPath(Path.Combine(_root, key));
        if (!full.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new InvalidOperationException("Document key escapes the store root.");
        return full;
    }

    private static string SanitizeExtension(string extension)
    {
        var ext = (extension ?? string.Empty).Trim().ToLowerInvariant();
        if (ext.Length is 0 or > 10 || !ext.StartsWith('.') || ext.Skip(1).Any(c => !char.IsAsciiLetterOrDigit(c)))
            return string.Empty;
        return ext;
    }
}
