namespace Nullref.CredentialVault.DataStorage.Configuration;

internal class RequirementSetConfiguration : IEntityTypeConfiguration<RequirementSet>
{
    public void Configure(EntityTypeBuilder<RequirementSet> builder)
    {
        builder.HasOne(x => x.Facility)
            .WithMany(x => x.RequirementSetList)
            .HasForeignKey(x => x.FacilityId)
            .OnDelete(DeleteBehavior.Restrict);

    }
}
