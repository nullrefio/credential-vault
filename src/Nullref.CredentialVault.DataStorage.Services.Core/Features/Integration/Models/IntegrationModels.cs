using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Integration.Models;

public class IntegrationErrorModel
{
    [Required]
    [LocalDateTimeRange]
    public LocalDateTime OccurredTimestamp { get; internal set; }

    [Required]
    [MaxLength(DbEntity.IntegrationEvent.MaxLengthValues.Message)]
    public string Message { get; internal set; }
}

/// <summary>How one outside connection is doing: whether it is connected, when it was last used, how much went through and what went wrong.</summary>
[ReadOnly(true)]
public class IntegrationCardModel
{
    /// <summary><c>HireHub</c>, <c>JobBoard</c> or <c>Vms</c>.</summary>
    [Required]
    [MaxLength(DbEntity.IntegrationEvent.MaxLengthValues.Service)]
    public string Service { get; internal set; }

    [Required]
    public bool Connected { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? LastActivityTimestamp { get; internal set; }

    /// <summary>Items that went through in the last seven days: standings pushed, badge or standing reads, submissions.</summary>
    [Required]
    public int ItemsLast7Days { get; internal set; }

    [Required]
    public int FailuresLast7Days { get; internal set; }

    public List<IntegrationErrorModel>? RecentErrors { get; internal set; }
}

[ReadOnly(true)]
public class IntegrationStatusModel : AbstractValidatableModel, IModel
{
    public List<IntegrationCardModel>? Cards { get; internal set; }
}

/// <summary>What one run of the standing push did.</summary>
[ReadOnly(true)]
public class PushRunModel : AbstractValidatableModel, IModel
{
    [Required]
    public int Pushed { get; internal set; }

    [Required]
    public int Failed { get; internal set; }

    /// <summary>Not sent because the connection is not set up for that clinician.</summary>
    [Required]
    public int Skipped { get; internal set; }
}

/// <summary>Whether a clinician is in HireHub and the standing it was last sent.</summary>
[ReadOnly(true)]
public class ClinicianIntegrationModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required]
    public bool InHirehub { get; internal set; }

    /// <summary>The standing word last sent (Verified, Expiring, Incomplete or Blocked).</summary>
    [MaxLength(DbEntity.IntegrationEvent.MaxLengthValues.Detail)]
    public string? Standing { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? LastPushedTimestamp { get; internal set; }
}
