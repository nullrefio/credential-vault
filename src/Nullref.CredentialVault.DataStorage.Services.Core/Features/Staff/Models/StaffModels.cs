using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Staff.Models;

/// <summary>A staff seat as an admin sees it. Never carries a password or hash.</summary>
[ReadOnly(true)]
public class StaffUserModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(AppendLast = true, MappedField = nameof(DbEntity.StaffUser.Id))]
    public Guid StaffUserId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.StaffUser.MaxLengthValues.Email)]
    public string Email { get; internal set; }

    [Required]
    [MaxLength(DbEntity.StaffUser.MaxLengthValues.DisplayName)]
    public string DisplayName { get; internal set; }

    [Required]
    [EnumDataType(typeof(StaffRoleConstants))]
    public StaffRoleConstants Role { get; internal set; }

    [Required]
    public bool IsActive { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? LastLoginTimestamp { get; internal set; }

    /// <summary>True for the caller's own seat: it cannot be demoted or deactivated here.</summary>
    [Required]
    public bool IsCurrentUser { get; internal set; }
}

/// <summary>
/// A new or re-issued setup link. The raw token is the secret in the link and is not recoverable afterwards (only its hash is
/// stored), so it is shown once, like a packet link.
/// </summary>
[ReadOnly(true)]
public class StaffSetupLinkModel : AbstractValidatableModel, IModel
{
    [Required]
    public StaffUserModel StaffUser { get; internal set; }

    [Required]
    [MaxLength(200)]
    public string Token { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime ExpiresTimestamp { get; internal set; }
}

public class CreateStaffUserModel : IValidatableObject, IModel
{
    [Required]
    [EmailAddress]
    [MaxLength(DbEntity.StaffUser.MaxLengthValues.Email)]
    [AutoTrim]
    public string Email { get; set; }

    [Required]
    [MaxLength(DbEntity.StaffUser.MaxLengthValues.DisplayName)]
    [AutoTrim]
    public string DisplayName { get; set; }

    [Required]
    [EnumDataType(typeof(StaffRoleConstants))]
    public StaffRoleConstants Role { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (Role == StaffRoleConstants.Unknown)
            yield return new ValidationResult("Choose a role.", [nameof(Role)]);
    }
}

public class UpdateStaffUserModel : IValidatableObject, IModel
{
    [Required]
    public Guid StaffUserId { get; set; }

    [Required]
    [MaxLength(DbEntity.StaffUser.MaxLengthValues.DisplayName)]
    [AutoTrim]
    public string DisplayName { get; set; }

    [Required]
    [EnumDataType(typeof(StaffRoleConstants))]
    public StaffRoleConstants Role { get; set; }

    [Required]
    public bool IsActive { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (Role == StaffRoleConstants.Unknown)
            yield return new ValidationResult("Choose a role.", [nameof(Role)]);
    }
}
