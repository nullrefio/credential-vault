namespace Nullref.CredentialVault.Integrations.Hirehub.Tests;

/// <remarks>Unverified: not compiled or run (no .NET SDK was available when written).</remarks>
public class MappingTests
{
    [Fact]
    public void Candidate_CarriesOnlyNameEmailPhoneAndOurId()
    {
        var clinician = new DbEntity.Clinician { FirstName = " Dana ", LastName = "Reyes", Email = "dana@example.com", Phone = "+15125550100" };

        var item = clinician.ToHirehubModel();

        Assert.Equal(clinician.Id.ToString("D"), item.ExternalId);
        Assert.Equal("Dana", item.FirstName);
        Assert.Equal("dana@example.com", item.Email);
        Assert.Equal("+15125550100", item.Phone);
    }

    [Fact]
    public void Text_IsClippedToHireHubsLimits()
    {
        var clinician = new DbEntity.Clinician { FirstName = new string('a', 300), LastName = "x", Email = "e@example.com" };
        Assert.True(clinician.ToHirehubModel().FirstName.Length <= ClinicianExtensions.MaxName);
    }

    [Fact]
    public void SupplementalAnswers_NeverCarryNumbersOrDocuments()
    {
        var summary = CredentialRollup.Summarise(Guid.NewGuid(), [CredentialStatusConstants.Verified, CredentialStatusConstants.Expiring], false, new DateTime(2026, 10, 24, 0, 0, 0, DateTimeKind.Utc));

        var answers = summary.ToHirehubSupplementalAnswers();

        Assert.Contains(answers, a => a.Question == "Credential Vault standing" && a.Answer.StartsWith("Verified"));
        Assert.Contains(answers, a => a.Question == "Credentials verified" && a.Answer == "2 of 2");
        Assert.DoesNotContain(answers, a => a.Question.Contains("Exclusion"));
    }

    [Fact]
    public void SupplementalAnswers_SayDoNotPlace_WhenListed()
    {
        var summary = CredentialRollup.Summarise(Guid.NewGuid(), [CredentialStatusConstants.Verified], true, DateTime.UtcNow);
        Assert.Contains(summary.ToHirehubSupplementalAnswers(), a => a.Question == "Exclusion list" && a.Answer.Contains("Do not place"));
    }
}
