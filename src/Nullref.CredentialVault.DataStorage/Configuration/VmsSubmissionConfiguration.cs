namespace Nullref.CredentialVault.DataStorage.Configuration;

internal class VmsSubmissionConfiguration : IEntityTypeConfiguration<VmsSubmission>
{
    public void Configure(EntityTypeBuilder<VmsSubmission> builder)
    {
        builder.PropertyJson(x => x.History);
        builder.HasOne(x => x.Assignment).WithMany().HasForeignKey(x => x.AssignmentId).OnDelete(DeleteBehavior.Restrict);
    }
}
