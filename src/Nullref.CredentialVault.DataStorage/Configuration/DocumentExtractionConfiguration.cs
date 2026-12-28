namespace Nullref.CredentialVault.DataStorage.Configuration;

internal class DocumentExtractionConfiguration : IEntityTypeConfiguration<DocumentExtraction>
{
    public void Configure(EntityTypeBuilder<DocumentExtraction> builder)
    {
        builder.PropertyJson(x => x.Fields);
        builder.HasOne(x => x.CredentialDocument).WithMany().HasForeignKey(x => x.CredentialDocumentId).OnDelete(DeleteBehavior.Cascade);
    }
}
