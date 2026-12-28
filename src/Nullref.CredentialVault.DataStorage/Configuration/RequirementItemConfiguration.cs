namespace Nullref.CredentialVault.DataStorage.Configuration;

internal class RequirementItemConfiguration : IEntityTypeConfiguration<RequirementItem>
{
    public void Configure(EntityTypeBuilder<RequirementItem> builder)
    {
        builder.HasOne(x => x.RequirementSet)
            .WithMany(x => x.RequirementItemList)
            .HasForeignKey(x => x.RequirementSetId)
            .OnDelete(DeleteBehavior.Restrict);

    }
}
