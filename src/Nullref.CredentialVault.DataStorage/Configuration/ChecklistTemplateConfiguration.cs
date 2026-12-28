namespace Nullref.CredentialVault.DataStorage.Configuration;

internal class ChecklistTemplateConfiguration : IEntityTypeConfiguration<ChecklistTemplate>
{
    public void Configure(EntityTypeBuilder<ChecklistTemplate> builder)
    {
        builder.PropertyJson(x => x.Content);
    }
}
