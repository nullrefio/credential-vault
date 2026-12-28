using Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Assignment;

public class AssignmentRulesTests
{
    private static readonly DateTime Today = new(2026, 6, 15, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime End = new(2026, 9, 15, 0, 0, 0, DateTimeKind.Utc);

    private static ItemFacts Item(CredentialTypeConstants type, string? sub = null, bool verified = true, bool throughEnd = true, bool compact = false, bool optional = false)
        => new(Guid.NewGuid(), type, sub, verified, throughEnd, compact, optional);

    private static CredentialFacts Cred(CredentialTypeConstants type, CredentialStatusConstants status, string? sub = null, string? state = "TX", DateTime? expiry = null)
        => new(Guid.NewGuid(), type, sub, state, status, expiry);

    private static ItemResult One(ItemFacts item, params CredentialFacts[] credentials)
        => AssignmentRules.Evaluate([item], credentials, "TX", End).Single();

    [Fact]
    public void NothingOnFile_IsMissing()
    {
        var result = One(Item(CredentialTypeConstants.LifeSupportCertificate, "ACLS"));

        Assert.Equal(GapKindConstants.Missing, result.Gap);
        Assert.Null(result.Match);
    }

    [Fact]
    public void ASubType_MatchesWithoutRegardToCase_AndABlsDoesNotMeetAnAcls()
    {
        var bls = Cred(CredentialTypeConstants.LifeSupportCertificate, CredentialStatusConstants.Verified, "BLS", expiry: End.AddDays(30));
        var acls = Cred(CredentialTypeConstants.LifeSupportCertificate, CredentialStatusConstants.Verified, "acls", expiry: End.AddDays(30));
        var need = Item(CredentialTypeConstants.LifeSupportCertificate, "ACLS");

        Assert.Equal(GapKindConstants.Missing, One(need, bls).Gap);
        Assert.Null(One(need, bls, acls).Gap);
        Assert.Equal(acls.Id, One(need, bls, acls).Match!.Id);
    }

    [Fact]
    public void ALineWithNoSubType_IsMetByAnyCredentialOfTheType()
    {
        var any = Cred(CredentialTypeConstants.LifeSupportCertificate, CredentialStatusConstants.Verified, "PALS", expiry: End.AddDays(1));

        Assert.Null(One(Item(CredentialTypeConstants.LifeSupportCertificate), any).Gap);
    }

    [Fact]
    public void AStateLicense_MustBeFromTheFacilitysState_UnlessTheCompactMatches()
    {
        var oklahoma = Cred(CredentialTypeConstants.StateLicense, CredentialStatusConstants.Verified, state: "OK", expiry: End.AddDays(100));
        var strict = Item(CredentialTypeConstants.StateLicense);
        var open = Item(CredentialTypeConstants.StateLicense, compact: true);

        Assert.Equal(GapKindConstants.Missing, One(strict, oklahoma).Gap);
        Assert.Equal(GapKindConstants.Missing, AssignmentRules.Evaluate([open], [oklahoma], "TX", End).Single().Gap);
        Assert.Null(AssignmentRules.Evaluate([open], [oklahoma], "TX", End, _ => true).Single().Gap);
        Assert.Equal(GapKindConstants.Missing, AssignmentRules.Evaluate([strict], [oklahoma], "TX", End, _ => true).Single().Gap);
    }

    [Fact]
    public void TheBestStatusWins_ThenTheLatestExpiry()
    {
        var expired = Cred(CredentialTypeConstants.StateLicense, CredentialStatusConstants.Expired, expiry: Today.AddDays(-5));
        var unverified = Cred(CredentialTypeConstants.StateLicense, CredentialStatusConstants.Unverified);
        var early = Cred(CredentialTypeConstants.StateLicense, CredentialStatusConstants.Verified, expiry: End.AddDays(10));
        var late = Cred(CredentialTypeConstants.StateLicense, CredentialStatusConstants.Verified, expiry: End.AddDays(400));

        Assert.Equal(late.Id, One(Item(CredentialTypeConstants.StateLicense), expired, unverified, early, late).Match!.Id);
        Assert.Equal(unverified.Id, One(Item(CredentialTypeConstants.StateLicense), expired, unverified).Match!.Id);
    }

    [Theory]
    [InlineData(CredentialStatusConstants.Flagged, GapKindConstants.Flagged)]
    [InlineData(CredentialStatusConstants.Rejected, GapKindConstants.Flagged)]
    [InlineData(CredentialStatusConstants.Expired, GapKindConstants.Expired)]
    [InlineData(CredentialStatusConstants.Unverified, GapKindConstants.Unverified)]
    public void EachBadStatus_HasItsOwnGap(CredentialStatusConstants status, GapKindConstants gap)
    {
        var result = One(Item(CredentialTypeConstants.StateLicense), Cred(CredentialTypeConstants.StateLicense, status, expiry: Today.AddDays(-1)));

        Assert.Equal(gap, result.Gap);
    }

    [Fact]
    public void ACredentialThatLapsesBeforeTheEnd_IsAGapWithTheDate_UnlessTheLineDoesNotCare()
    {
        var expiry = End.AddDays(-30);
        var credential = Cred(CredentialTypeConstants.LifeSupportCertificate, CredentialStatusConstants.Verified, "BLS", expiry: expiry);

        var strict = One(Item(CredentialTypeConstants.LifeSupportCertificate, "BLS"), credential);
        var relaxed = One(Item(CredentialTypeConstants.LifeSupportCertificate, "BLS", throughEnd: false), credential);
        var onTheLastDay = One(Item(CredentialTypeConstants.LifeSupportCertificate, "BLS"), Cred(CredentialTypeConstants.LifeSupportCertificate, CredentialStatusConstants.Verified, "BLS", expiry: End));

        Assert.Equal(GapKindConstants.ExpiresBeforeEnd, strict.Gap);
        Assert.Equal(expiry, strict.LapsesOn);
        Assert.Null(relaxed.Gap);
        Assert.Null(onTheLastDay.Gap);
    }

    [Fact]
    public void AnUnverifiedCredential_MeetsALineThatDoesNotNeedVerification()
    {
        var credential = Cred(CredentialTypeConstants.Immunization, CredentialStatusConstants.Unverified, "MMR");

        Assert.Null(One(Item(CredentialTypeConstants.Immunization, "MMR", verified: false), credential).Gap);
        Assert.Equal(GapKindConstants.Unverified, One(Item(CredentialTypeConstants.Immunization, "MMR"), credential).Gap);
    }

    [Fact]
    public void AnExpiringCredential_StillCounts()
    {
        var credential = Cred(CredentialTypeConstants.StateLicense, CredentialStatusConstants.Expiring, expiry: End.AddDays(5));

        Assert.Null(One(Item(CredentialTypeConstants.StateLicense), credential).Gap);
    }

    private static ItemResult Result(GapKindConstants? gap, bool optional = false)
        => new(Item(CredentialTypeConstants.StateLicense, optional: optional), null, gap, null);

    [Fact]
    public void Readiness_NoGapsIsReady_AndAnOptionalGapIsIgnored()
    {
        Assert.Equal(ReadinessStatusConstants.Ready, AssignmentRules.Readiness([Result(null)], End, Today));
        Assert.Equal(ReadinessStatusConstants.Ready, AssignmentRules.Readiness([Result(GapKindConstants.Missing, optional: true)], End, Today));
        Assert.Equal(ReadinessStatusConstants.Ready, AssignmentRules.Readiness([], End, Today));
    }

    [Fact]
    public void Readiness_OnlyLapsingLater_IsAtRisk()
    {
        Assert.Equal(ReadinessStatusConstants.AtRisk, AssignmentRules.Readiness([Result(GapKindConstants.ExpiresBeforeEnd), Result(null)], Today.AddDays(60), Today));
    }

    [Fact]
    public void Readiness_Unverified_IsAtRiskOnlyWhenTheStartIsWithinTwoWeeks()
    {
        Assert.Equal(ReadinessStatusConstants.AtRisk, AssignmentRules.Readiness([Result(GapKindConstants.Unverified)], Today.AddDays(14), Today));
        Assert.Equal(ReadinessStatusConstants.AtRisk, AssignmentRules.Readiness([Result(GapKindConstants.Unverified)], Today.AddDays(-3), Today));
        Assert.Equal(ReadinessStatusConstants.NotReady, AssignmentRules.Readiness([Result(GapKindConstants.Unverified)], Today.AddDays(15), Today));
    }

    [Theory]
    [InlineData(GapKindConstants.Missing)]
    [InlineData(GapKindConstants.Expired)]
    [InlineData(GapKindConstants.Flagged)]
    public void Readiness_AMissingExpiredOrFlaggedItem_IsNotReady_EvenWithOthersAtRisk(GapKindConstants gap)
    {
        Assert.Equal(ReadinessStatusConstants.NotReady, AssignmentRules.Readiness([Result(gap), Result(GapKindConstants.ExpiresBeforeEnd)], Today.AddDays(2), Today));
    }

    [Fact]
    public void Describe_NamesTheProblemAndTheDate()
    {
        var name = AssignmentRules.NameOf(CredentialTypeConstants.LifeSupportCertificate, "ACLS");

        Assert.Equal("Life-support certificate (ACLS)", name);
        Assert.Equal("Life-support certificate (ACLS): not on file", AssignmentRules.Describe(GapKindConstants.Missing, name, null));
        Assert.Contains("expires Feb 14, 2027, before the assignment ends", AssignmentRules.Describe(GapKindConstants.ExpiresBeforeEnd, name, new DateTime(2027, 2, 14)));
    }
}
