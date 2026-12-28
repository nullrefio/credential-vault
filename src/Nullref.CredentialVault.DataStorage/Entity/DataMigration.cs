namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// A C# data migration the runner has applied (standards section 6, step 5). A migration that runs on every deploy is not
/// recorded here.
/// </summary>
public class DataMigration : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Name = 200;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed(isUnique: true), MaxLength(MaxLengthValues.Name)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public DateTime AppliedTimestamp { get; set; } = DateTime.UtcNow;
}
