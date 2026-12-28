using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Nullref.CredentialVault.DataStorage.Services.Core.RecurringJobs;

/// <summary>
/// Runs the two monitoring sweeps on timers. A singleton that takes only <see cref="IServiceScopeFactory"/> and opens a
/// scope per run (standards section 22). Off unless <c>Monitoring:Enabled</c> is true, read at every tick so the kill switch
/// works without a restart where the configuration source reloads.
/// </summary>
/// <remarks>
/// Written for one API instance. Two instances would both sweep; the alert dedupe keys keep that harmless, but the
/// NpiData rate limit would be spent twice. Intervals: <c>Monitoring:ExpiryIntervalHours</c> (default 24),
/// <c>Monitoring:MetricSnapshotIntervalHours</c> (default 24; one snapshot per UTC day whatever the interval), <c>Monitoring:ChangeFeedIntervalMinutes</c> (default 60), <c>Monitoring:NursysIntervalMinutes</c> (default 60) <c>Monitoring:ScreeningIntervalSeconds</c> (default 15), <c>Monitoring:IntegrationPushIntervalMinutes</c> (default 15; also needs <c>Integrations:HirehubPushEnabled</c>) and <c>Monitoring:VmsIntervalSeconds</c> (default 15) and <c>Monitoring:MessageDeliveryIntervalSeconds</c> (default 15; also needs
/// <c>Messaging:Enabled</c>). The expiry sweep also runs once shortly after start-up.
/// </remarks>
public sealed class MonitoringWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IConfiguration _configuration;
    private readonly ILogger _logger;

    public MonitoringWorker(IServiceScopeFactory scopes, IConfiguration configuration, ILoggerFactory loggerFactory)
    {
        _scopes = scopes.ThrowIfArgumentNull();
        _configuration = configuration.ThrowIfArgumentNull();
        _logger = loggerFactory.ThrowIfArgumentNull().CreateLogger<MonitoringWorker>();
    }

    /// <summary>How often the loop wakes to see whether a sweep is due.</summary>
    internal TimeSpan Tick { get; set; } = TimeSpan.FromSeconds(5);

    private DateTime _nextExpiry = DateTime.MinValue;
    private DateTime _nextFeed = DateTime.MinValue;
    private DateTime _nextDelivery = DateTime.MinValue;
    private DateTime _nextSnapshot = DateTime.MinValue;
    private DateTime _nextNursys = DateTime.MinValue;
    private DateTime _nextScreening = DateTime.MinValue;
    private DateTime _nextPush = DateTime.MinValue;
    private DateTime _nextVms = DateTime.MinValue;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        using var timer = new PeriodicTimer(Tick);

        do
        {
            try
            {
                await RunDue(DateTime.UtcNow, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Monitoring tick failed; trying again next tick.");
            }
        }
        while (!stoppingToken.IsCancellationRequested && await WaitNext(timer, stoppingToken));
    }

    internal async Task RunDue(DateTime utcNow, CancellationToken cancellationToken)
    {
        if (!_configuration.GetValue("Monitoring:Enabled", false)) return;

        if (utcNow >= _nextDelivery && _configuration.GetValue("Messaging:Enabled", true))
        {
            _nextDelivery = utcNow.AddSeconds(Math.Max(5, _configuration.GetValue("Monitoring:MessageDeliveryIntervalSeconds", 15)));
            await Run<IMonitoringSweeps>(x => x.RunMessageDeliverySweep(), "message delivery");
        }

        if (utcNow >= _nextScreening)
        {
            _nextScreening = utcNow.AddSeconds(Math.Max(5, _configuration.GetValue("Monitoring:ScreeningIntervalSeconds", 15)));
            await Run<IMonitoringSweeps>(x => x.RunScreeningSweep(), "screening");
        }

        if (utcNow >= _nextVms)
        {
            _nextVms = utcNow.AddSeconds(Math.Max(5, _configuration.GetValue("Monitoring:VmsIntervalSeconds", 15)));
            await Run<IMonitoringSweeps>(x => x.RunVmsSweep(), "vms");
        }

        if (utcNow >= _nextPush)
        {
            _nextPush = utcNow.AddMinutes(Math.Max(1, _configuration.GetValue("Monitoring:IntegrationPushIntervalMinutes", 15)));
            await Run<IMonitoringSweeps>(x => x.RunIntegrationPushSweep(), "integration push");
        }

        if (utcNow >= _nextNursys)
        {
            _nextNursys = utcNow.AddMinutes(Math.Max(1, _configuration.GetValue("Monitoring:NursysIntervalMinutes", 60)));
            await Run<IMonitoringSweeps>(x => x.RunNursysSweep(), "nursys");
        }

        if (utcNow >= _nextExpiry)
        {
            _nextExpiry = utcNow.AddHours(Math.Max(1, _configuration.GetValue("Monitoring:ExpiryIntervalHours", 24)));
            await Run<IMonitoringSweeps>(x => x.RunExpirySweep(), "expiry");
        }

        if (utcNow >= _nextSnapshot)
        {
            _nextSnapshot = utcNow.AddHours(Math.Max(1, _configuration.GetValue("Monitoring:MetricSnapshotIntervalHours", 24)));
            await Run<IMonitoringSweeps>(x => x.RunMetricSnapshotSweep(), "metric snapshot");
        }

        if (utcNow >= _nextFeed)
        {
            _nextFeed = utcNow.AddMinutes(Math.Max(5, _configuration.GetValue("Monitoring:ChangeFeedIntervalMinutes", 60)));
            await Run<IMonitoringSweeps>(x => x.RunChangeFeedSweep(), "change feed");
        }
    }

    private async Task Run<T>(Func<T, Task<int>> sweep, string name) where T : notnull
    {
        // A fresh scope per sweep, so a failed one leaves no tracked state behind for the next.
        try
        {
            using var scope = _scopes.CreateScope();
            var raised = await sweep(scope.ServiceProvider.GetRequiredService<T>());
            _logger.LogInformation("Monitoring {Sweep} sweep finished; {Raised} alert(s) raised.", name, raised);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Monitoring {Sweep} sweep failed.", name);
        }
    }

    private static async Task<bool> WaitNext(PeriodicTimer timer, CancellationToken token)
    {
        try
        {
            return await timer.WaitForNextTickAsync(token);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
