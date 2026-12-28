namespace Nullref.CredentialVault.DataStorage;

public class DataContext : Nullref.EFCore.Extensions.ContextBase
{
    // EntityDebugValidator runs on every SaveChanges in Debug builds only (standards.md section 5): the
    // database never stores Guid.Empty or DateTime.MinValue / an Unspecified-kind DateTime.
#if DEBUG
    private const bool ValidateData = true;
#else
    private const bool ValidateData = false;
#endif

    public DataContext(IContextStartup startup, DbContextOptions options) : base(startup, options)
    {
        ChangeTracker.LazyLoadingEnabled = false;
    }

    public virtual DbSet<Brand> Brand { get; protected set; } = null!;
    public virtual DbSet<StaffUser> StaffUser { get; protected set; } = null!;
    public virtual DbSet<Clinician> Clinician { get; protected set; } = null!;
    public virtual DbSet<Credential> Credential { get; protected set; } = null!;
    public virtual DbSet<CredentialDocument> CredentialDocument { get; protected set; } = null!;
    public virtual DbSet<Verification> Verification { get; protected set; } = null!;
    public virtual DbSet<ExclusionCheck> ExclusionCheck { get; protected set; } = null!;
    public virtual DbSet<NpiFeedCursor> NpiFeedCursor { get; protected set; } = null!;
    public virtual DbSet<ReferenceRequest> ReferenceRequest { get; protected set; } = null!;
    public virtual DbSet<Alert> Alert { get; protected set; } = null!;
    public virtual DbSet<Packet> Packet { get; protected set; } = null!;
    public virtual DbSet<PacketItem> PacketItem { get; protected set; } = null!;
    public virtual DbSet<PacketAccess> PacketAccess { get; protected set; } = null!;
    public virtual DbSet<PasswordResetToken> PasswordResetToken { get; protected set; } = null!;
    public virtual DbSet<Message> Message { get; protected set; } = null!;
    public virtual DbSet<MessageTemplate> MessageTemplate { get; protected set; } = null!;
    public virtual DbSet<ContactPreference> ContactPreference { get; protected set; } = null!;
    public virtual DbSet<Facility> Facility { get; protected set; } = null!;
    public virtual DbSet<RequirementSet> RequirementSet { get; protected set; } = null!;
    public virtual DbSet<RequirementItem> RequirementItem { get; protected set; } = null!;
    public virtual DbSet<Assignment> Assignment { get; protected set; } = null!;
    public virtual DbSet<AssignmentGap> AssignmentGap { get; protected set; } = null!;
    public virtual DbSet<AssignmentReadinessEvent> AssignmentReadinessEvent { get; protected set; } = null!;
    public virtual DbSet<MetricSnapshot> MetricSnapshot { get; protected set; } = null!;
    public virtual DbSet<ReportExport> ReportExport { get; protected set; } = null!;
    public virtual DbSet<CredentialRevision> CredentialRevision { get; protected set; } = null!;
    public virtual DbSet<NursysEnrollment> NursysEnrollment { get; protected set; } = null!;
    public virtual DbSet<CompactJurisdiction> CompactJurisdiction { get; protected set; } = null!;
    public virtual DbSet<HealthItemType> HealthItemType { get; protected set; } = null!;
    public virtual DbSet<RecordAccess> RecordAccess { get; protected set; } = null!;
    public virtual DbSet<ScreeningOrder> ScreeningOrder { get; protected set; } = null!;
    public virtual DbSet<Signature> Signature { get; protected set; } = null!;
    public virtual DbSet<ChecklistTemplate> ChecklistTemplate { get; protected set; } = null!;
    public virtual DbSet<DocumentExtraction> DocumentExtraction { get; protected set; } = null!;
    public virtual DbSet<IntegrationEvent> IntegrationEvent { get; protected set; } = null!;
    public virtual DbSet<PartnerApiKey> PartnerApiKey { get; protected set; } = null!;
    public virtual DbSet<VmsSubmission> VmsSubmission { get; protected set; } = null!;
    public virtual DbSet<ChecklistAssignment> ChecklistAssignment { get; protected set; } = null!;
    public virtual DbSet<AttestationTemplate> AttestationTemplate { get; protected set; } = null!;
    public virtual DbSet<DataMigration> DataMigration { get; protected set; } = null!;

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseLazyLoadingProxies(false);
        optionsBuilder.UseSnakeCaseNamingConvention();
        base.OnConfiguring(optionsBuilder);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasCollation(DatabaseConstantValues.CollationName, locale: "en-u-ks-primary", provider: "icu", deterministic: false);
        modelBuilder.UseCollation(DatabaseConstantValues.CollationName);

        modelBuilder.ApplyIgnoreConfigurations([System.Reflection.Assembly.GetExecutingAssembly()]);
        modelBuilder.ApplyConfigurationsFromAssembly(System.Reflection.Assembly.GetExecutingAssembly());

        base.OnModelCreating(modelBuilder);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<string>().UseCollation(DatabaseConstantValues.CollationName);

        // Set all floating point precision to numeric(18,4)
        const string NumericSetting = "numeric(18,4)";
        configurationBuilder.Properties<decimal>().HaveColumnType(NumericSetting);
        configurationBuilder.Properties<decimal?>().HaveColumnType(NumericSetting);
        configurationBuilder.Properties<double>().HaveColumnType(NumericSetting);
        configurationBuilder.Properties<double?>().HaveColumnType(NumericSetting);
        configurationBuilder.Properties<float>().HaveColumnType(NumericSetting);
        configurationBuilder.Properties<float?>().HaveColumnType(NumericSetting);

        base.ConfigureConventions(configurationBuilder);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        Validate();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        Validate();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void Validate()
    {
        if (!ValidateData) return;
        var list = ChangeTracker.Entries()
            .Where(x => x.State is EntityState.Added or EntityState.Modified)
            .Select(x => x.Entity)
            .OfType<IEntity>()
            .ToList();
        Nullref.Common.EFFunctional.EntityDebugValidator.ValidateDates(list);
        Nullref.Common.EFFunctional.EntityDebugValidator.ValidateGuids(list);
    }

    public virtual void DeleteItem<T>(T entity)
        where T : class, IEntity
    {
        if (entity == null) return;
        Set<T>().Remove(entity);
    }
}
