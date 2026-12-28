namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// One day's value of one Insights metric, overall (<see cref="BrandId"/> null) or for one brand. Written once per day by the
/// snapshot sweep, so the dashboard can draw a trend without recomputing history.
/// </summary>
public class MetricSnapshot : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int MetricKey = 100;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    /// <summary>The UTC day the value describes.</summary>
    [Required]
    [Indexed(name: "MetricSnapshotDayKeyBrand", columnIndex: 0)]
    public DateTime SnapshotDate { get; set; }

    [Required, MaxLength(MaxLengthValues.MetricKey)]
    [Indexed(name: "MetricSnapshotDayKeyBrand", columnIndex: 1)]
    public string MetricKey { get; set; } = string.Empty;

    [Indexed(name: "MetricSnapshotDayKeyBrand", columnIndex: 2)]
    public Guid? BrandId { get; set; }

    [Required]
    public decimal Value { get; set; }

    public virtual Brand? Brand { get; set; }
}
