using C300.Submissions;

namespace C300.Tests;

public class TriageHelperTests
{
    [Fact]
    public void SuggestedPriority_CriticalImpact_IsCritical()
    {
        Assert.Equal(ThreatLevel.Critical, TriageHelper.SuggestedPriority(ImpactLevel.Critical, UrgencyLevel.Low));
        Assert.Equal(ThreatLevel.Critical, TriageHelper.SuggestedPriority(ImpactLevel.Critical, UrgencyLevel.Critical));
    }

    [Fact]
    public void SuggestedPriority_HighImpactHighUrgency_IsCritical()
    {
        Assert.Equal(ThreatLevel.Critical, TriageHelper.SuggestedPriority(ImpactLevel.High, UrgencyLevel.High));
        Assert.Equal(ThreatLevel.Critical, TriageHelper.SuggestedPriority(ImpactLevel.High, UrgencyLevel.Critical));
    }

    [Fact]
    public void SuggestedPriority_HighImpactMediumUrgency_IsHigh()
    {
        Assert.Equal(ThreatLevel.High, TriageHelper.SuggestedPriority(ImpactLevel.High, UrgencyLevel.Medium));
        Assert.Equal(ThreatLevel.High, TriageHelper.SuggestedPriority(ImpactLevel.High, UrgencyLevel.Low));
    }

    [Fact]
    public void SuggestedPriority_MediumImpactHighUrgency_IsHigh()
    {
        Assert.Equal(ThreatLevel.High, TriageHelper.SuggestedPriority(ImpactLevel.Medium, UrgencyLevel.High));
        Assert.Equal(ThreatLevel.High, TriageHelper.SuggestedPriority(ImpactLevel.Medium, UrgencyLevel.Critical));
    }

    [Fact]
    public void SuggestedPriority_MediumImpactMediumUrgency_IsMedium()
    {
        Assert.Equal(ThreatLevel.Medium, TriageHelper.SuggestedPriority(ImpactLevel.Medium, UrgencyLevel.Medium));
        Assert.Equal(ThreatLevel.Medium, TriageHelper.SuggestedPriority(ImpactLevel.Medium, UrgencyLevel.Low));
    }

    [Fact]
    public void SuggestedPriority_LowImpact_IsLow()
    {
        Assert.Equal(ThreatLevel.Low, TriageHelper.SuggestedPriority(ImpactLevel.Low, UrgencyLevel.Critical));
        Assert.Equal(ThreatLevel.Low, TriageHelper.SuggestedPriority(ImpactLevel.Low, UrgencyLevel.Low));
    }
}