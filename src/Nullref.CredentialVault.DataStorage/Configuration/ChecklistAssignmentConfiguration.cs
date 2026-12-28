namespace Nullref.CredentialVault.DataStorage.Configuration;

internal class ChecklistAssignmentConfiguration : IEntityTypeConfiguration<ChecklistAssignment>
{
    public void Configure(EntityTypeBuilder<ChecklistAssignment> builder)
    {
        builder.HasOne(x => x.Clinician).WithMany().HasForeignKey(x => x.ClinicianId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ChecklistTemplate).WithMany().HasForeignKey(x => x.ChecklistTemplateId).OnDelete(DeleteBehavior.Restrict);
        builder.PropertyJson(x => x.Answers);
    }
}
