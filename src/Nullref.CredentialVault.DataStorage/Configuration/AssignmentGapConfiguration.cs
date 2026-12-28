namespace Nullref.CredentialVault.DataStorage.Configuration;

internal class AssignmentGapConfiguration : IEntityTypeConfiguration<AssignmentGap>
{
    public void Configure(EntityTypeBuilder<AssignmentGap> builder)
    {
        builder.HasOne(x => x.Assignment)
            .WithMany(x => x.AssignmentGapList)
            .HasForeignKey(x => x.AssignmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.RequirementItem)
            .WithMany()
            .HasForeignKey(x => x.RequirementItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Credential)
            .WithMany()
            .HasForeignKey(x => x.CredentialId)
            .OnDelete(DeleteBehavior.Restrict);

    }
}
