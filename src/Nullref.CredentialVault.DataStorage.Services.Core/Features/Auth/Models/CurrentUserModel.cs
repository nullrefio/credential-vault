using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Models;

/// <summary>
/// Who the bearer token belongs to and what the website may offer them. The token carries only <c>staff</c> or
/// <c>clinician</c>; the seat role and permissions are read from the database here, the same source the API checks on
/// every call, so the UI hides exactly what the server would refuse (and the server still refuses it).
/// </summary>
[ReadOnly(true)]
public class CurrentUserModel : AbstractValidatableModel, IModel
{
    public readonly struct MaxLengthValues
    {
        public const int Role = 20;
        public const int DisplayName = 200;
    }

    [Required]
    public Guid UserId { get; internal set; }

    /// <summary><c>staff</c> or <c>clinician</c>.</summary>
    [Required]
    [MaxLength(MaxLengthValues.Role)]
    public string Role { get; internal set; }

    [Required]
    [MaxLength(MaxLengthValues.DisplayName)]
    public string DisplayName { get; internal set; }

    /// <summary>The clinician record this sign-in owns; null for staff. Clients use this, never <see cref="UserId"/>, to address the clinician's own record.</summary>
    public Guid? ClinicianId { get; internal set; }

    /// <summary>The staff seat role; null for a clinician.</summary>
    [EnumDataType(typeof(StaffRoleConstants))]
    public StaffRoleConstants? SeatRole { get; internal set; }

    /// <summary>What the seat may do, in enum order. Empty for a clinician (their access is to their own record).</summary>
    public List<PermissionConstants> Permissions { get; internal set; } = [];
}
