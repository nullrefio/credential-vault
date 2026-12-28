namespace Nullref.CredentialVault.DataStorage.Configuration;

internal class AssignmentReadinessEventConfiguration : IEntityTypeConfiguration<AssignmentReadinessEvent>
{
    public void Configure(EntityTypeBuilder<AssignmentReadinessEvent> builder)
    {
        builder.HasOne(x => x.Assignment)
            .WithMany()
            .HasForeignKey(x => x.AssignmentId)
            .OnDelete(DeleteBehavior.Restrict);

    }
}
