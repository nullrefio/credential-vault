namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// An agency staff seat. Facilities never get accounts; they open packets through a private link.
/// </summary>
public class StaffUser : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Email = 254;
        public const int DisplayName = 200;
        public const int PasswordHash = 500;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed(isUnique: true), MaxLength(MaxLengthValues.Email)]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(MaxLengthValues.DisplayName)]
    public string DisplayName { get; set; } = string.Empty;

    [Required, MaxLength(MaxLengthValues.PasswordHash)]
    public string PasswordHash { get; set; } = string.Empty;

    [Required, Indexed, EnumConstraint(typeof(StaffRoleConstants))]
    public StaffRoleConstants Role { get; set; } = StaffRoleConstants.Unknown;

    [Required]
    public bool IsActive { get; set; } = true;

    public DateTime? LastLoginTimestamp { get; set; }
}
