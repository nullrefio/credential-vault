namespace Nullref.CredentialVault.DataStorage.Configuration;

internal class NursysEnrollmentConfiguration : IEntityTypeConfiguration<NursysEnrollment>
{
    public void Configure(EntityTypeBuilder<NursysEnrollment> builder)
    {
        builder.HasOne(x => x.Clinician).WithMany().HasForeignKey(x => x.ClinicianId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Credential).WithMany().HasForeignKey(x => x.CredentialId).OnDelete(DeleteBehavior.Restrict);
    }
}
