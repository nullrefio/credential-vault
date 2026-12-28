namespace Nullref.CredentialVault.DataStorage.Configuration;

internal class VerificationConfiguration : IEntityTypeConfiguration<Verification>
{
    public void Configure(EntityTypeBuilder<Verification> builder)
    {
        // Restrict: verifications are historical facts.
        builder.HasOne(x => x.Credential)
            .WithMany(x => x.VerificationList)
            .HasForeignKey(x => x.CredentialId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.EvidenceDocument)
            .WithMany()
            .HasForeignKey(x => x.EvidenceDocumentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
