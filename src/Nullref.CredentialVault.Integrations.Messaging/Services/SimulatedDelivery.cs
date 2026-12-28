namespace Nullref.CredentialVault.Integrations.Messaging.Services;

/// <summary>
/// The fake provider callback: what a delivery-status webhook would say for a simulated message, decided from the message
/// alone so a test and the demo agree. The message delivery sweep asks this for every <c>sim-</c> message.
/// </summary>
public static class SimulatedDelivery
{
    public const string ProviderIdPrefix = "sim-";

    /// <summary>Addresses ending this domain bounce, so the failure screens can be shown.</summary>
    public const string BounceDomain = "@bounce.example";

    /// <summary>Numbers ending this fail to deliver.</summary>
    public const string FailingNumberSuffix = "0000";

    public static string NewProviderId() => ProviderIdPrefix + Guid.NewGuid().ToString("N");

    public static bool IsSimulated(string? providerMessageId)
        => providerMessageId is not null && providerMessageId.StartsWith(ProviderIdPrefix, StringComparison.Ordinal);

    /// <summary>True when the simulated provider would report this recipient as undeliverable.</summary>
    public static bool Undeliverable(MessageChannelConstants channel, string toAddress)
        => channel == MessageChannelConstants.Sms
            ? toAddress.EndsWith(FailingNumberSuffix, StringComparison.Ordinal)
            : toAddress.EndsWith(BounceDomain, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// How long after sending the callback arrives: 2 to 20 seconds, fixed per message (taken from the id) so the same message
    /// always takes the same time.
    /// </summary>
    public static TimeSpan Delay(string providerMessageId)
    {
        var hash = 17;
        foreach (var c in providerMessageId) hash = unchecked(hash * 31 + c);
        return TimeSpan.FromSeconds(2 + (uint)hash % 19);
    }
}

/// <summary>Keeps addresses out of logs: <c>d***@example.com</c>.</summary>
public static class Redact
{
    public static string Email(string address)
    {
        var at = address.IndexOf('@');
        return at <= 1 ? "***" + (at >= 0 ? address[at..] : string.Empty) : address[0] + "***" + address[at..];
    }
}
