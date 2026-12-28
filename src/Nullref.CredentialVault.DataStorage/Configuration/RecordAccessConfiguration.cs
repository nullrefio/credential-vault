namespace Nullref.CredentialVault.DataStorage.Configuration;

internal class RecordAccessConfiguration : IEntityTypeConfiguration<RecordAccess>
{
    public void Configure(EntityTypeBuilder<RecordAccess> builder)
    {
        // No foreign keys: the log outlives the rows it describes.
    }
}
