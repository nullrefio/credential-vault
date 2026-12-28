namespace Nullref.CredentialVault.DataStorage.Configuration;

internal class AlertConfiguration : IEntityTypeConfiguration<Alert>
{
    public void Configure(EntityTypeBuilder<Alert> builder)
    {
        builder.HasOne(x => x.Clinician)
            .WithMany()
            .HasForeignKey(x => x.ClinicianId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Credential)
            .WithMany()
            .HasForeignKey(x => x.CredentialId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
