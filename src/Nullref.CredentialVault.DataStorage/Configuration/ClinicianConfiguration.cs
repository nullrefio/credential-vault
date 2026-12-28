namespace Nullref.CredentialVault.DataStorage.Configuration;

internal class ClinicianConfiguration : IEntityTypeConfiguration<Clinician>
{
    public void Configure(EntityTypeBuilder<Clinician> builder)
    {
        // Restrict: ContextBase forces it globally; a brand with clinicians is never deleted.
        builder.HasOne(x => x.Brand)
            .WithMany(x => x.ClinicianList)
            .HasForeignKey(x => x.BrandId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
