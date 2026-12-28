namespace Nullref.CredentialVault.DataStorage.Configuration;

internal class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
{
    public void Configure(EntityTypeBuilder<Assignment> builder)
    {
        builder.HasOne(x => x.Clinician)
            .WithMany()
            .HasForeignKey(x => x.ClinicianId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Facility)
            .WithMany()
            .HasForeignKey(x => x.FacilityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.RequirementSet)
            .WithMany()
            .HasForeignKey(x => x.RequirementSetId)
            .OnDelete(DeleteBehavior.Restrict);

    }
}
