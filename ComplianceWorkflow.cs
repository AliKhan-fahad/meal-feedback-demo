namespace QualityCompliance;

public enum Severity { Low, Medium, High }
public enum FindingStatus { Open, Assigned, CorrectionSubmitted, Verified, Closed }
public enum ComplianceRole { Reviewer, ActionOwner, Verifier }
public enum ComplianceAction { Assign, SubmitCorrection, Verify, RejectCorrection, Close }

public sealed record CreateFinding(string Category, string Observation, Severity Severity, DateTimeOffset DueAt);
public sealed record FindingAction(ComplianceAction Action, ComplianceRole Role,
    string? Owner = null, string? Note = null, string? EvidenceReference = null);
public sealed record FindingEvent(int Version, DateTimeOffset At, ComplianceAction Action,
    ComplianceRole Role, string Detail);
public sealed record FindingSnapshot(Guid Id, string Category, string Observation, Severity Severity,
    DateTimeOffset CreatedAt, DateTimeOffset DueAt, FindingStatus Status, string? Owner,
    string? CorrectiveAction, string? EvidenceReference, int Version, FindingEvent[] History);
public sealed class ComplianceException(string message) : Exception(message);

public sealed class Finding
{
    private readonly List<FindingEvent> _history = [];

    private Finding(string category, string observation, Severity severity, DateTimeOffset dueAt)
    {
        Id = Guid.NewGuid();
        Category = category;
        Observation = observation;
        Severity = severity;
        DueAt = dueAt;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; }
    public string Category { get; }
    public string Observation { get; }
    public Severity Severity { get; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset DueAt { get; }
    public FindingStatus Status { get; private set; }
    public string? Owner { get; private set; }
    public string? CorrectiveAction { get; private set; }
    public string? EvidenceReference { get; private set; }
    public int Version { get; private set; }

    public static Finding Create(CreateFinding request)
    {
        if (string.IsNullOrWhiteSpace(request.Category) || string.IsNullOrWhiteSpace(request.Observation))
            throw new ComplianceException("Category and observation are required.");
        if (!Enum.IsDefined(request.Severity)) throw new ComplianceException("Unknown severity.");
        if (request.DueAt <= DateTimeOffset.UtcNow)
            throw new ComplianceException("Due date must be in the future.");
        if (request.Category.Length > 80 || request.Observation.Length > 1000)
            throw new ComplianceException("Category or observation is too long.");
        return new Finding(request.Category.Trim(), request.Observation.Trim(), request.Severity,
            request.DueAt);
    }

    public void Apply(FindingAction command)
    {
        if (!Enum.IsDefined(command.Action) || !Enum.IsDefined(command.Role))
            throw new ComplianceException("Unknown action or role.");
        switch (command.Action)
        {
            case ComplianceAction.Assign:
                Require(FindingStatus.Open, ComplianceRole.Reviewer, command.Role);
                if (string.IsNullOrWhiteSpace(command.Owner))
                    throw new ComplianceException("An action owner is required.");
                Owner = command.Owner.Trim();
                Status = FindingStatus.Assigned;
                break;
            case ComplianceAction.SubmitCorrection:
                Require(FindingStatus.Assigned, ComplianceRole.ActionOwner, command.Role);
                if (string.IsNullOrWhiteSpace(command.Note) ||
                    string.IsNullOrWhiteSpace(command.EvidenceReference))
                    throw new ComplianceException("Correction and evidence reference are required.");
                CorrectiveAction = command.Note.Trim();
                EvidenceReference = command.EvidenceReference.Trim();
                Status = FindingStatus.CorrectionSubmitted;
                break;
            case ComplianceAction.Verify:
                Require(FindingStatus.CorrectionSubmitted, ComplianceRole.Verifier, command.Role);
                Status = FindingStatus.Verified;
                break;
            case ComplianceAction.RejectCorrection:
                Require(FindingStatus.CorrectionSubmitted, ComplianceRole.Verifier, command.Role);
                if (string.IsNullOrWhiteSpace(command.Note))
                    throw new ComplianceException("A rejection reason is required.");
                CorrectiveAction = null;
                EvidenceReference = null;
                Status = FindingStatus.Assigned;
                break;
            case ComplianceAction.Close:
                Require(FindingStatus.Verified, ComplianceRole.Reviewer, command.Role);
                Status = FindingStatus.Closed;
                break;
        }
        Version++;
        _history.Add(new FindingEvent(Version, DateTimeOffset.UtcNow, command.Action,
            command.Role, command.Note?.Trim() ?? ""));
    }

    public FindingSnapshot Snapshot() => new(Id, Category, Observation, Severity, CreatedAt, DueAt,
        Status, Owner, CorrectiveAction, EvidenceReference, Version, [.. _history]);

    private void Require(FindingStatus status, ComplianceRole role, ComplianceRole actual)
    {
        if (Status != status || actual != role)
            throw new ComplianceException($"Action requires {status} status and {role} role.");
    }
}
