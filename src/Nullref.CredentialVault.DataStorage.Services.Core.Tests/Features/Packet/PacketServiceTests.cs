using Nullref.CredentialVault.DataStorage.Services.Core.Features.CredentialDocument.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Packet.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Packet.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Packet;

public class PacketServiceTests : TestBase
{
    public PacketServiceTests(ITestOutputHelper output) : base(output)
    {
    }

    private readonly InMemoryDocumentStore _store = new();

    private PacketService Packets => new(serviceConfiguration, _store, Exports, new Nullref.CredentialVault.Infrastructure.Reports.QuestPdfRenderer(), reportSettings);

    private DbEntity.Credential VerifiedCredential(Guid? clinicianId = null, DateTime? expiry = null)
    {
        var credential = AddCredential(clinicianId ?? Clinician.Id, expiry: expiry ?? Now.AddDays(400), status: CredentialStatusConstants.Verified);
        AddVerification(credential.Id, VerificationStatusConstants.Verified, VerificationSourceConstants.NpiDataStateBoard);
        return credential;
    }

    private Task<CreatedPacketModel> CreatePacket(params DbEntity.Credential[] credentials)
        => CreatePacket(false, credentials);

    private Task<CreatedPacketModel> CreatePacket(bool includeEvidence, params DbEntity.Credential[] credentials)
        => Packets.Create(new CreatePacketModel
        {
            ClinicianId = Clinician.Id,
            Title = "Hospital onboarding",
            RecipientNote = "For the medical staff office.",
            CredentialIds = credentials.Select(x => x.Id).ToList(),
            IncludeEvidence = includeEvidence,
        });

    private Task<CredentialDocumentContentModel> Download(string token, Guid documentId)
        => Packets.GetDocument(new DownloadPacketDocumentModel { Token = token, CredentialDocumentId = documentId, IpAddress = "203.0.113.9", UserAgent = "test-agent" });

    private Task<PublicPacketModel> View(string token, string? ip = "203.0.113.9")
        => Packets.View(new ViewPacketModel { Token = token, IpAddress = ip, UserAgent = "test-agent" });

    [Fact]
    public async Task Create_ReturnsTheTokenOnceAndStoresOnlyItsHash()
    {
        var created = await CreatePacket(VerifiedCredential());

        var stored = await context.Packet.AsNoTracking().SingleAsync();
        Assert.NotEqual(created.Token, stored.TokenHash);
        Assert.Equal(SecureToken.Hash(created.Token), stored.TokenHash);
        Assert.True(created.Token.Length >= 43); // 256 bits, base64url
        Assert.Equal(Now.AddDays(30), stored.ExpiresTimestamp);
        Assert.Equal(Admin.Id, stored.CreatedByUserId);
    }

    [Theory]
    [InlineData(CredentialStatusConstants.Unverified)]
    [InlineData(CredentialStatusConstants.Expired)]
    [InlineData(CredentialStatusConstants.Flagged)]
    [InlineData(CredentialStatusConstants.Rejected)]
    public async Task Create_CredentialNotCurrentlyGood_Rejected(CredentialStatusConstants status)
    {
        var credential = AddCredential(Clinician.Id, status: status);

        await Assert.ThrowsAsync<RequestValidationException>(() => CreatePacket(credential));
    }

    [Fact]
    public async Task Create_ExpiringCredential_Allowed()
    {
        var credential = AddCredential(Clinician.Id, status: CredentialStatusConstants.Expiring, expiry: Now.AddDays(40));

        var created = await CreatePacket(credential);

        Assert.Equal(1, created.Packet.ItemCount);
    }

    [Fact]
    public async Task Create_CredentialOfAnotherClinician_Rejected()
    {
        var other = VerifiedCredential(AddClinician().Id);

        await Assert.ThrowsAsync<RequestValidationException>(() => CreatePacket(other));
    }

    [Fact]
    public async Task Create_NoCredentials_Rejected()
        => await Assert.ThrowsAsync<RequestValidationException>(() => CreatePacket());

    [Fact]
    public async Task Create_AsViewer_Forbidden()
    {
        var credential = VerifiedCredential();
        SignInAs(AddStaff(StaffRoleConstants.Viewer).Id);

        await Assert.ThrowsAsync<ForbiddenException>(() => CreatePacket(credential));
    }

    [Fact]
    public async Task View_ValidToken_ReturnsOnlyWhatWasPutInThePacketAndLogsTheView()
    {
        var included = VerifiedCredential();
        VerifiedCredential(); // on the record, but not in the packet
        var created = await CreatePacket(included);
        SignOut();

        var view = await View(created.Token);

        var item = Assert.Single(view.Items);
        Assert.Equal(included.Number, item.Number);
        Assert.Equal(CredentialStatusConstants.Verified, item.Status);
        Assert.Equal(VerificationSourceConstants.NpiDataStateBoard, item.VerifiedSource);
        var access = await context.PacketAccess.AsNoTracking().SingleAsync();
        Assert.Equal("203.0.113.9", access.IpAddress);
        Assert.Equal("test-agent", access.UserAgent);
    }

    [Fact]
    public async Task View_ShowsLiveStatusNotTheOneItHadWhenBuilt()
    {
        var credential = VerifiedCredential();
        var created = await CreatePacket(credential);
        Now = Now.AddDays(1);
        AddVerification(credential.Id, VerificationStatusConstants.Discrepancy, checkedAt: Now);
        await Status.Recompute(credential.Id);
        SignOut();

        var view = await View(created.Token);

        Assert.Equal(CredentialStatusConstants.Flagged, Assert.Single(view.Items).Status);
    }

    [Fact]
    public async Task View_LeavesOutACredentialDeletedSinceBuilding()
    {
        var kept = VerifiedCredential();
        var removed = VerifiedCredential();
        var created = await CreatePacket(kept, removed);
        var row = await context.Credential.SingleAsync(x => x.Id == removed.Id);
        row.DeletedAt = Now;
        await context.SaveChangesAsync();
        SignOut();

        var view = await View(created.Token);

        Assert.Equal(kept.Number, Assert.Single(view.Items).Number);
    }

    [Fact]
    public async Task View_WrongExpiredAndRevokedTokens_AreTheSameFailure()
    {
        var live = await CreatePacket(VerifiedCredential());
        var toRevoke = await CreatePacket(VerifiedCredential());
        var willExpire = await Packets.Create(new CreatePacketModel
        {
            ClinicianId = Clinician.Id,
            Title = "Short",
            ExpiresInDays = 1,
            CredentialIds = [(await context.Credential.AsNoTracking().FirstAsync()).Id],
        });
        await Packets.Revoke(toRevoke.Packet.PacketId);
        Now = Now.AddDays(2);
        SignOut();

        var wrong = await Assert.ThrowsAsync<UnauthorizedException>(() => View("not-a-real-token"));
        var revoked = await Assert.ThrowsAsync<UnauthorizedException>(() => View(toRevoke.Token));
        var expired = await Assert.ThrowsAsync<UnauthorizedException>(() => View(willExpire.Token));

        Assert.Equal(wrong.Message, revoked.Message);
        Assert.Equal(wrong.Message, expired.Message);
        Assert.Equal(0, await context.PacketAccess.CountAsync()); // failures are not views
        Assert.NotNull(await View(live.Token)); // 30 days outlives the two-day jump
    }

    [Fact]
    public async Task View_ClinicianRemoved_Closed()
    {
        var created = await CreatePacket(VerifiedCredential());
        var clinician = await context.Clinician.SingleAsync(x => x.Id == Clinician.Id);
        clinician.DeletedAt = Now;
        await context.SaveChangesAsync();
        SignOut();

        await Assert.ThrowsAsync<UnauthorizedException>(() => View(created.Token));
    }

    [Fact]
    public async Task View_EmptyToken_Rejected()
        => await Assert.ThrowsAsync<RequestValidationException>(() => View(""));

    [Fact]
    public async Task Revoke_Twice_KeepsTheFirstTimestamp()
    {
        var created = await CreatePacket(VerifiedCredential());
        var first = await Packets.Revoke(created.Packet.PacketId);
        Now = Now.AddHours(3);

        var second = await Packets.Revoke(created.Packet.PacketId);

        Assert.True(second.IsClosed);
        Assert.Equal(first.RevokedTimestamp, second.RevokedTimestamp);
    }

    [Fact]
    public async Task GetForClinician_CountsViews()
    {
        var created = await CreatePacket(VerifiedCredential());
        SignOut();
        await View(created.Token);
        await View(created.Token);
        SignInAs(Admin.Id);

        var list = await Packets.GetForClinician(Clinician.Id);

        Assert.Equal(2, Assert.Single(list.Items).ViewCount);
        Assert.Equal(2, (await Packets.GetAccessLog(created.Packet.PacketId)).Items.Count());
    }

    [Fact]
    public async Task View_WithoutEvidence_ListsNoFiles()
    {
        var credential = VerifiedCredential();
        AddDocument(Clinician.Id, credential.Id);
        var created = await CreatePacket(credential);

        var view = await View(created.Token);

        Assert.False(view.IncludeEvidence);
        Assert.Empty(Assert.Single(view.Items).Documents);
    }

    [Fact]
    public async Task View_WithEvidence_ListsOnlyFilesAttachedToPacketCredentials()
    {
        var inPacket = VerifiedCredential();
        var notInPacket = VerifiedCredential();
        var attached = AddDocument(Clinician.Id, inPacket.Id);
        AddDocument(Clinician.Id, notInPacket.Id);
        AddDocument(Clinician.Id); // not attached to any credential
        var created = await CreatePacket(true, inPacket);

        var view = await View(created.Token);

        Assert.True(view.IncludeEvidence);
        Assert.Equal(attached.Id, Assert.Single(Assert.Single(view.Items).Documents).CredentialDocumentId);
    }

    [Fact]
    public async Task GetDocument_ReturnsTheBytesAndLogsADownloadThatIsNotAView()
    {
        var credential = VerifiedCredential();
        var document = AddDocument(Clinician.Id, credential.Id);
        _store.Put(document.StorageKey, [1, 2, 3, 4]);
        var created = await CreatePacket(true, credential);
        SignOut();

        var content = await Download(created.Token, document.Id);

        Assert.Equal(new byte[] { 1, 2, 3, 4 }, content.Content);
        Assert.Equal(document.FileName, content.FileName);
        var log = await context.PacketAccess.AsNoTracking().SingleAsync();
        Assert.Equal(document.Id, log.CredentialDocumentId);

        SignInAs(Admin.Id);
        Assert.Equal(0, Assert.Single((await Packets.GetForClinician(Clinician.Id)).Items).ViewCount);
        var entry = Assert.Single((await Packets.GetAccessLog(created.Packet.PacketId)).Items);
        Assert.Equal(document.FileName, entry.FileName);
    }

    [Fact]
    public async Task GetDocument_PacketBuiltWithoutEvidence_Unauthorized()
    {
        var credential = VerifiedCredential();
        var document = AddDocument(Clinician.Id, credential.Id);
        _store.Put(document.StorageKey, [1]);
        var created = await CreatePacket(credential);

        await Assert.ThrowsAsync<UnauthorizedException>(() => Download(created.Token, document.Id));
    }

    [Fact]
    public async Task GetDocument_FileNotInThisPacket_Unauthorized()
    {
        var credential = VerifiedCredential();
        var other = VerifiedCredential();
        var foreign = AddDocument(Clinician.Id, other.Id);
        var otherClinician = AddClinician();
        var strangers = AddDocument(otherClinician.Id, AddCredential(otherClinician.Id, status: CredentialStatusConstants.Verified).Id);
        _store.Put(foreign.StorageKey, [1]);
        _store.Put(strangers.StorageKey, [1]);
        var created = await CreatePacket(true, credential);

        await Assert.ThrowsAsync<UnauthorizedException>(() => Download(created.Token, foreign.Id));
        await Assert.ThrowsAsync<UnauthorizedException>(() => Download(created.Token, strangers.Id));
        Assert.Empty(context.PacketAccess);
    }

    [Fact]
    public async Task GetDocument_RevokedPacket_Unauthorized()
    {
        var credential = VerifiedCredential();
        var document = AddDocument(Clinician.Id, credential.Id);
        _store.Put(document.StorageKey, [1]);
        var created = await CreatePacket(true, credential);
        await Packets.Revoke(created.Packet.PacketId);

        await Assert.ThrowsAsync<UnauthorizedException>(() => Download(created.Token, document.Id));
    }

    [Fact]
    public async Task GetDocument_WrongToken_Unauthorized()
        => await Assert.ThrowsAsync<UnauthorizedException>(() => Download("not-a-real-token", Guid.NewGuid()));

    private static bool IsPdf(byte[] bytes) => bytes.Length > 4 && bytes[0] == '%' && bytes[1] == 'P' && bytes[2] == 'D' && bytes[3] == 'F';

    [Fact]
    public async Task GetPdf_ForStaff_IsAPdf_AndIsLoggedInTheExportLog()
    {
        var created = await CreatePacket(VerifiedCredential(), VerifiedCredential());

        var file = await Packets.GetPdf(created.Packet.PacketId);

        Assert.True(IsPdf(file.Bytes));
        Assert.EndsWith(".pdf", file.FileName);
        var log = await context.ReportExport.AsNoTracking().SingleAsync();
        Assert.Equal("packet", log.ReportKey);
        Assert.Equal(file.Sha256, log.FileSha256);
        Assert.Empty(context.PacketAccess);
    }

    [Fact]
    public async Task GetPublicPdf_LogsAView_AndRefusesBadTokens()
    {
        var created = await CreatePacket(VerifiedCredential());

        var file = await Packets.GetPublicPdf(new ViewPacketModel { Token = created.Token, IpAddress = "203.0.113.9", UserAgent = "test-agent" });

        Assert.True(IsPdf(file.Bytes));
        Assert.Equal("203.0.113.9", Assert.Single(context.PacketAccess).IpAddress);
        Assert.Empty(context.ReportExport);

        await Packets.Revoke(created.Packet.PacketId);
        await Assert.ThrowsAsync<UnauthorizedException>(() => Packets.GetPublicPdf(new ViewPacketModel { Token = created.Token }));
        await Assert.ThrowsAsync<UnauthorizedException>(() => Packets.GetPublicPdf(new ViewPacketModel { Token = "nope" }));
        Assert.Single(context.PacketAccess);
    }

    [Fact]
    public void PacketPdf_HasOneVerificationRecordPerCredential_AndNamesNoStaff()
    {
        var items = new[]
        {
            new Core.Features.Packet.Utilities.PacketCertificate(CredentialTypeConstants.StateLicense, "TX Board", "TX", "A1", null, CredentialStatusConstants.Verified,
                VerificationSourceConstants.NpiDataStateBoard, null, true, "abc123"),
            new Core.Features.Packet.Utilities.PacketCertificate(CredentialTypeConstants.TbTest, null, null, null, null, CredentialStatusConstants.Verified, null, null, false, null),
        };

        var document = Core.Features.Packet.Utilities.PacketPdf.ToDocument("Title", "Ann Lee", "123", null, default, default, items);

        Assert.Equal(3, document.Sections.Count);
        var rows = document.Sections[1].Table!.Rows;
        Assert.Contains(rows, r => r[0] == "Checked by" && r[1] == "Automatic check");
        Assert.Contains(rows, r => r[1] == "abc123");
        Assert.Contains(document.Sections[2].Table!.Rows, r => r[0] == "Checked against" && r[1] == "No check on record");
    }

    [Fact]
    public void PacketPdf_ShowsTheSkillsSummaryAndTheClinicianSignatureBlock()
    {
        var items = new[]
        {
            new Core.Features.Packet.Utilities.PacketCertificate(CredentialTypeConstants.SkillsChecklist, "Self-assessment", null, "CL-1", null, CredentialStatusConstants.Verified,
                VerificationSourceConstants.ClinicianAttestation, null, false, null, ["ICU: 3.4 of 4 across 7 skills"],
                new Core.Features.Packet.Utilities.PacketSignature("Dana Reyes", default, "ff00")),
        };

        var rows = Core.Features.Packet.Utilities.PacketPdf.ToDocument("Title", "Dana Reyes", null, null, default, default, items).Sections[1].Table!.Rows;

        Assert.Contains(rows, r => r[0] == "Skills summary" && r[1].Contains("ICU: 3.4"));
        Assert.Contains(rows, r => r[0] == "Signed by" && r[1] == "Dana Reyes");
        Assert.Contains(rows, r => r[1] == "ff00");
    }
}
