namespace Nullref.CredentialVault.DataStorage.Configuration;

internal class ExclusionCheckConfiguration : IEntityTypeConfiguration<ExclusionCheck>
{
    public void Configure(EntityTypeBuilder<ExclusionCheck> builder)
    {
        // Restrict: exclusion checks are historical facts.
        builder.HasOne(x => x.Clinician)
            .WithMany()
            .HasForeignKey(x => x.ClinicianId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.EvidenceDocument)
            .WithMany()
            .HasForeignKey(x => x.EvidenceDocumentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
