namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Insight.Utilities;

/// <summary>The metric keys, as stored in <c>metric_snapshot.metric_key</c> and sent to the website. Never rename one.</summary>
public static class InsightKeys
{
    public const string ReadinessRate = "readiness.rate";
    public const string CliniciansClearedRate = "clinicians.cleared.rate";
    public const string TimeToClearMedian = "time_to_clear.median_days";
    public const string TimeToClearP90 = "time_to_clear.p90_days";
    public const string TimeToReadyMedian = "assignment.time_to_ready.median_days";
    public const string RevenueAtRisk = "revenue_at_risk";
    public const string RevenueProtected = "revenue_protected";
    public const string QueuePending = "queue.pending";
    public const string QueueAgeMedian = "queue.age.median_hours";
    public const string QueueAgeP90 = "queue.age.p90_hours";
    public const string ThroughputPerCredentialer = "throughput.per_credentialer";
    public const string AutomationRate = "automation.rate";
    public const string PacketsSent = "packets.sent";
    public const string PacketsOpenedRate = "packets.opened.rate";
    public const string PacketsTimeToFirstOpen = "packets.time_to_first_open.median_hours";
    public const string AlertsOpen = "alerts.open";
    public const string AlertsTimeToAck = "alerts.time_to_ack.median_hours";
    public const string MessagesDeliveredRate = "messages.delivered.rate";
    public const string ExclusionHitsOpen = "exclusion.hits.open";

    public static readonly IReadOnlyList<string> All =
    [
        ReadinessRate, CliniciansClearedRate, TimeToClearMedian, TimeToClearP90, TimeToReadyMedian, RevenueAtRisk, RevenueProtected,
        QueuePending, QueueAgeMedian, QueueAgeP90, ThroughputPerCredentialer, AutomationRate, PacketsSent, PacketsOpenedRate,
        PacketsTimeToFirstOpen, AlertsOpen, AlertsTimeToAck, MessagesDeliveredRate, ExclusionHitsOpen,
    ];

    /// <summary>Figures that describe how things stand now rather than what happened in a window. Only these get a daily snapshot that means something on its own day.</summary>
    public static readonly IReadOnlySet<string> PointInTime = new HashSet<string>
    {
        ReadinessRate, CliniciansClearedRate, RevenueAtRisk, QueuePending, QueueAgeMedian, QueueAgeP90, AlertsOpen, ExclusionHitsOpen,
    };
}
