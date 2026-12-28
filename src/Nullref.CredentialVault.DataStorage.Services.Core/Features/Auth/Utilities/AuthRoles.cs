namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Utilities;

/// <summary>
/// The two bearer-token roles. Staff seat roles (<see cref="StaffRoleConstants"/>) are deliberately not
/// in the token; they are read from the database on every call.
/// </summary>
public static class AuthRoles
{
    public const string Staff = "staff";
    public const string Clinician = "clinician";
}
