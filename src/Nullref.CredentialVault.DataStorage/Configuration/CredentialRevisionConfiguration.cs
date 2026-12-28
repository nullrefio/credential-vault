namespace Nullref.CredentialVault.DataStorage.Configuration;

internal class CredentialRevisionConfiguration : IEntityTypeConfiguration<CredentialRevision>
{
    public void Configure(EntityTypeBuilder<CredentialRevision> builder)
    {
        // Restrict: revisions are historical facts. Credentials are soft-deleted, so the row is never removed under them.
        builder.HasOne(x => x.Credential)
            .WithMany()
            .HasForeignKey(x => x.CredentialId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
