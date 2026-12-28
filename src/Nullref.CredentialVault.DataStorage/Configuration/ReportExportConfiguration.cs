namespace Nullref.CredentialVault.DataStorage.Configuration;

internal class ReportExportConfiguration : IEntityTypeConfiguration<ReportExport>
{
    public void Configure(EntityTypeBuilder<ReportExport> builder)
    {
        // Restrict: an export is a historical fact, and so is who made it.
        builder.HasOne(x => x.StaffUser)
            .WithMany()
            .HasForeignKey(x => x.StaffUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
