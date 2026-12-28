using Nullref.CredentialVault.DataStorage.Services.Core.Features.Insight.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Insight;

public class InsightRulesTests
{
    [Fact]
    public void Median_OddEvenAndEmpty()
    {
        Assert.Equal(3m, InsightRules.Median([5, 1, 3]));
        Assert.Equal(2.5m, InsightRules.Median([1, 2, 3, 4]));
        Assert.Null(InsightRules.Median([]));
    }

    [Fact]
    public void Percentile_IsNearestRank()
    {
        var values = Enumerable.Range(1, 10).Select(x => (double)x).ToArray();
        Assert.Equal(9m, InsightRules.Percentile(values, 90));
        Assert.Equal(10m, InsightRules.Percentile(values, 100));
        Assert.Equal(1m, InsightRules.Percentile(values, 1));
        Assert.Null(InsightRules.Percentile([], 90));
    }

    [Fact]
    public void Rate_IsAPercentage_AndNullWhenThereIsNothingToDivideBy()
    {
        Assert.Equal(66.7m, InsightRules.Rate(2, 3));
        Assert.Equal(0m, InsightRules.Rate(0, 4));
        Assert.Null(InsightRules.Rate(0, 0));
    }

    [Theory]
    [InlineData(VerificationSourceConstants.Manual, false)]
    [InlineData(VerificationSourceConstants.Unknown, false)]
    [InlineData(VerificationSourceConstants.NpiDataStateBoard, true)]
    [InlineData(VerificationSourceConstants.NpiDataExclusion, true)]
    [InlineData(VerificationSourceConstants.Nursys, true)]
    public void IsAutomatic_IsEverythingButAPerson(VerificationSourceConstants source, bool expected)
        => Assert.Equal(expected, InsightRules.IsAutomatic(source));

    [Fact]
    public void RevenueBetween_IsRateTimesHoursPerDay_AndNeverCountsDaysAlreadyGone()
    {
        var today = new DateTime(2026, 6, 15);
        // $100 x 35 h/week = $500 a day.
        Assert.Equal(5000m, InsightRules.RevenueBetween(100m, 35m, today.AddDays(5), today.AddDays(15), today));
        // Started a week ago: only the 10 days still ahead count.
        Assert.Equal(5000m, InsightRules.RevenueBetween(100m, 35m, today.AddDays(-7), today.AddDays(10), today));
        Assert.Equal(0m, InsightRules.RevenueBetween(100m, 35m, today.AddDays(-30), today.AddDays(-1), today));
        Assert.Equal(0m, InsightRules.RevenueBetween(null, 35m, today, today.AddDays(10), today));
        Assert.Equal(0m, InsightRules.RevenueBetween(100m, null, today, today.AddDays(10), today));
    }

    [Fact]
    public void AtRiskFrom_IsTheLapseDateOnlyWhenThatIsTheOnlyTrouble()
    {
        var start = new DateTime(2026, 7, 1);
        var lapse = new DateTime(2026, 7, 20);
        var lapseOnly = new[] { (GapKindConstants.ExpiresBeforeEnd, (DateTime?)lapse), (GapKindConstants.ExpiresBeforeEnd, (DateTime?)lapse.AddDays(30)) };
        Assert.Equal(lapse, InsightRules.AtRiskFrom(start, lapseOnly));

        var mixed = new[] { (GapKindConstants.ExpiresBeforeEnd, (DateTime?)lapse), (GapKindConstants.Missing, (DateTime?)null) };
        Assert.Equal(start, InsightRules.AtRiskFrom(start, mixed));
        Assert.Equal(start, InsightRules.AtRiskFrom(start, []));
    }
}
