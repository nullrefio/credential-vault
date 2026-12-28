namespace Nullref.CredentialVault.DataStorage.Configuration;

internal class ScreeningOrderConfiguration : IEntityTypeConfiguration<ScreeningOrder>
{
    public void Configure(EntityTypeBuilder<ScreeningOrder> builder)
    {
        builder.HasOne(x => x.Clinician).WithMany().HasForeignKey(x => x.ClinicianId).OnDelete(DeleteBehavior.Restrict);
    }
}
