namespace Nullref.CredentialVault.DataStorage.Configuration;

internal class CredentialDocumentConfiguration : IEntityTypeConfiguration<CredentialDocument>
{
    public void Configure(EntityTypeBuilder<CredentialDocument> builder)
    {
        builder.HasOne(x => x.Clinician)
            .WithMany()
            .HasForeignKey(x => x.ClinicianId)
            .OnDelete(DeleteBehavior.Restrict);

        // Restrict: delete the metadata row explicitly after the file is removed from IDocumentStore.
        builder.HasOne(x => x.Credential)
            .WithMany(x => x.CredentialDocumentList)
            .HasForeignKey(x => x.CredentialId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
