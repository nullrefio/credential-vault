namespace Nullref.CredentialVault.DataStorage.Configuration;

internal class ReferenceRequestConfiguration : IEntityTypeConfiguration<ReferenceRequest>
{
    public void Configure(EntityTypeBuilder<ReferenceRequest> builder)
    {
        builder.HasOne(x => x.Clinician)
            .WithMany()
            .HasForeignKey(x => x.ClinicianId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Credential)
            .WithMany()
            .HasForeignKey(x => x.CredentialId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.PropertyJson(x => x.Responses);
    }
}
