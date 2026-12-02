using QualityCompliance;

namespace QualityCompliance.Tests;

public class WorkflowTests
{
    [Fact]
    public void Finding_requires_evidence_and_verification_before_closure()
    {
        var finding = NewFinding();
        finding.Apply(new(ComplianceAction.Assign, ComplianceRole.Reviewer, Owner: "Demo Team"));

        Assert.Throws<ComplianceException>(() => finding.Apply(new(
            ComplianceAction.SubmitCorrection, ComplianceRole.ActionOwner, Note: "Fixed")));
        Assert.Equal(1, finding.Version);

        finding.Apply(new(ComplianceAction.SubmitCorrection, ComplianceRole.ActionOwner,
            Note: "Rechecked sample item", EvidenceReference: "sample-evidence-1"));
        Assert.Throws<ComplianceException>(() => finding.Apply(new(ComplianceAction.Close, ComplianceRole.Reviewer)));
        finding.Apply(new(ComplianceAction.Verify, ComplianceRole.Verifier));
        finding.Apply(new(ComplianceAction.Close, ComplianceRole.Reviewer));

        Assert.Equal(FindingStatus.Closed, finding.Status);
        Assert.Equal(4, finding.Snapshot().History.Length);
    }

    [Fact]
    public void Rejected_correction_returns_to_owner_with_reason()
    {
        var finding = NewFinding();
        finding.Apply(new(ComplianceAction.Assign, ComplianceRole.Reviewer, Owner: "Demo Team"));
        finding.Apply(new(ComplianceAction.SubmitCorrection, ComplianceRole.ActionOwner,
            Note: "Attempted fix", EvidenceReference: "sample-evidence-1"));
        Assert.Throws<ComplianceException>(() => finding.Apply(new(
            ComplianceAction.RejectCorrection, ComplianceRole.Verifier)));
        finding.Apply(new(ComplianceAction.RejectCorrection, ComplianceRole.Verifier,
            Note: "More evidence needed"));

        Assert.Equal(FindingStatus.Assigned, finding.Status);
        Assert.Equal("More evidence needed", finding.Snapshot().History.Last().Detail);
    }

    [Fact]
    public void Wrong_role_does_not_change_state()
    {
        var finding = NewFinding();
        Assert.Throws<ComplianceException>(() => finding.Apply(new(
            ComplianceAction.Assign, ComplianceRole.ActionOwner, Owner: "Demo Team")));
        Assert.Equal(FindingStatus.Open, finding.Status);
        Assert.Equal(0, finding.Version);
    }

    private static Finding NewFinding() => Finding.Create(new("Equipment", "Fictional check",
        Severity.Medium, DateTimeOffset.UtcNow.AddDays(7)));
}
