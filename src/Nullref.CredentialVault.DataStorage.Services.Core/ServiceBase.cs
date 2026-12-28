using Microsoft.Extensions.Logging;
using Nullref.Common.ModelBases.Exceptions;

namespace Nullref.CredentialVault.DataStorage.Services.Core;

public interface IServiceConfiguration
{
    DataContext Context { get; }
    ILoggerFactory LoggerFactory { get; }
    IUserContextService UserContextService { get; }
    ICacheProvider LocalCache { get; }
    IDateService DateService { get; }
    IRequestOrigin Origin { get; }
}

[ScopedLifetime]
public class ServiceConfiguration : IServiceConfiguration
{
    public ServiceConfiguration(
        DataContext context,
        ILoggerFactory loggerFactory,
        IUserContextService userContextService,
        ICacheProvider localCache,
        IDateService dateService,
        IRequestOrigin? origin = null)
    {
        Context = context;
        LoggerFactory = loggerFactory;
        UserContextService = userContextService;
        LocalCache = localCache;
        DateService = dateService;
        Origin = origin ?? new RequestOrigin();
    }

    public DataContext Context { get; }
    public ILoggerFactory LoggerFactory { get; }
    public IUserContextService UserContextService { get; }
    public ICacheProvider LocalCache { get; }
    public IDateService DateService { get; }
    public IRequestOrigin Origin { get; }
}

/// <summary>
/// The base every feature service derives from.
/// </summary>
/// <remarks>
/// The calling account is <c>_userContextService.UserId</c>: a <see cref="Guid"/> that is either a
/// <c>StaffUser.Id</c> or a <c>Clinician.Id</c>, the only two login-able types. The middleware puts it
/// there once per request from the validated bearer token. Never take the caller as a method
/// argument. An anonymous request leaves it at <see cref="Guid.Empty"/>, which matches no account row.
/// </remarks>
public abstract class ServiceBase : DatabaseService
{
    protected readonly IServiceConfiguration _serviceConfiguration;
    protected ICacheProvider _localCache => _serviceConfiguration.LocalCache;

    /// <summary>The clock. Services read the current time from here so a test can pin it (standards.md section 12).</summary>
    protected IDateService _dateService => _serviceConfiguration.DateService;

    protected ServiceBase(IServiceConfiguration serviceConfiguration)
        : base(serviceConfiguration.Context, serviceConfiguration.LoggerFactory, serviceConfiguration.UserContextService)
    {
        _serviceConfiguration = serviceConfiguration.ThrowIfArgumentNull();
    }
}

public abstract class DatabaseService : LoggerContainer
{
    protected readonly IUserContextService _userContextService;
    protected readonly DataContext _context;
    private readonly DisposableCollector _collector = new();

    protected DatabaseService(DataContext context, ILoggerFactory loggerFactory, IUserContextService userContextService)
        : base(loggerFactory)
    {
        _context = context.ThrowIfArgumentNull();
        _userContextService = userContextService.ThrowIfArgumentNull();
        _collector.Add(_logger.WithScope(new
        {
            userContextService.ScopeId,
            userContextService.TrackingId,
        }));
    }

    public IUserContextService UserContextService => _userContextService;

    /// <summary>
    /// The caller's staff seat, required to be active and to hold one of <paramref name="allowedRoles"/>
    /// (<see cref="StaffRoleConstants.Admin"/> always passes). Anyone else (a clinician id matches no
    /// seat, a deactivated seat, a Viewer asked to write) is a 403.
    /// </summary>
    /// <remarks>
    /// Checked against the database on every call rather than carried as a token claim, so changing a
    /// role or deactivating a seat takes effect immediately instead of when the token expires.
    /// </remarks>
    protected async Task<DbEntity.StaffUser> GetCallerStaff(params StaffRoleConstants[] allowedRoles)
    {
        var seat = await _context.StaffUser
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == _userContextService.UserId);

        if (seat is null || !seat.IsActive)
            throw new ForbiddenException();

        if (seat.Role != StaffRoleConstants.Admin && allowedRoles.Length > 0 && !allowedRoles.Contains(seat.Role))
            throw new ForbiddenException();

        return seat;
    }

    /// <summary>
    /// Passes when the caller <b>is</b> the clinician, or is an active staff seat with one of
    /// <paramref name="staffRoles"/> (any role when none are given). Anything else is a 403, and a
    /// clinician id that does not exist is a 404 for staff only: a clinician asking about someone else's
    /// id learns nothing.
    /// </summary>
    protected async Task EnsureStaffOrSelf(Guid clinicianId, params StaffRoleConstants[] staffRoles)
    {
        if (clinicianId != Guid.Empty && _userContextService.UserId == clinicianId)
            return;

        await GetCallerStaff(staffRoles);
    }

    /// <summary>True when the caller is the clinician themselves (not staff).</summary>
    protected bool IsCallerClinician(Guid clinicianId)
        => clinicianId != Guid.Empty && _userContextService.UserId == clinicianId;

    protected override void Dispose(bool disposing)
    {
        (_collector as IDisposable).Dispose();
        base.Dispose(disposing);
    }
}

/// <remarks>
/// Deliberately <b>not</b> <c>[ScopedLifetime]</c>. The API registers it by hand, once, and forwards
/// <c>IUserContextService</c> to that same instance (standards.md section 13).
/// </remarks>
public class UserContextModel : BaseUserContextService
{
    public override bool HasUserValue => UserId != Guid.Empty;
}

public class ConfigHelper
{
    public static string SiteName => "Credential Vault";
    public static string SiteUrl => "http://localhost:5694";
}
