using Microsoft.EntityFrameworkCore;
using Nullref.CredentialVault.Infrastructure;
using Serilog;

namespace Nullref.CredentialVault.DataStorage.Migrations.Manual;

/// <summary>
/// Encrypts the files that were uploaded before <c>Documents:EncryptionKey</c> was set (Part G). Safe to repeat: a file that is already encrypted is left
/// alone. Added to the run only when a key is configured, since with no key there is nothing to encrypt with.
/// </summary>
public sealed class EncryptExistingDocuments : IDataMigrationStep
{
    private readonly EncryptedDocumentStore _store;

    public EncryptExistingDocuments(EncryptedDocumentStore store) => _store = store;

    public string Name => "20261027-encrypt-existing-documents";

    public async Task Run(DataContext context)
    {
        var keys = await context.CredentialDocument.AsNoTracking().Select(x => x.StorageKey).ToListAsync();
        var changed = 0;
        foreach (var key in keys)
            if (await _store.EncryptExisting(key)) changed++;

        Log.Information("Encrypted {Count} of {Total} stored files", changed, keys.Count);
    }
}
