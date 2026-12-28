using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Models;

/// <summary>The outcome of asking for an automated check.</summary>
[ReadOnly(true)]
public class AutomaticCheckResultModel : AbstractValidatableModel, IModel
{
    /// <summary>True when nothing automated could check the credential and nothing was written.</summary>
    [Required]
    public bool RequiresManual { get; internal set; }

    [Required]
    [MaxLength(500)]
    public string Message { get; internal set; }

    /// <summary>The row that was written, when a check ran.</summary>
    public VerificationModel? Verification { get; internal set; }
}
