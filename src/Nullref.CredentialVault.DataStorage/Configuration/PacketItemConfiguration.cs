namespace Nullref.CredentialVault.DataStorage.Configuration;

internal class PacketItemConfiguration : IEntityTypeConfiguration<PacketItem>
{
    public void Configure(EntityTypeBuilder<PacketItem> builder)
    {
        builder.HasOne(x => x.Packet)
            .WithMany(x => x.PacketItemList)
            .HasForeignKey(x => x.PacketId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Credential)
            .WithMany()
            .HasForeignKey(x => x.CredentialId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
