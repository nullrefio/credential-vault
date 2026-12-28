namespace Nullref.CredentialVault.DataStorage.Configuration;

internal class PacketAccessConfiguration : IEntityTypeConfiguration<PacketAccess>
{
    public void Configure(EntityTypeBuilder<PacketAccess> builder)
    {
        // Restrict: access log rows are historical facts.
        builder.HasOne(x => x.Packet)
            .WithMany(x => x.PacketAccessList)
            .HasForeignKey(x => x.PacketId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
