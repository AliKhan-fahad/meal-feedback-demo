# Quality & Compliance Workflow Demo

An original .NET 9 API for inspection findings and corrective actions. It models assignment, evidence-backed correction, independent verification, rejection for rework, and final closure. The dashboard exposes date, category, severity, and overdue views.

> **Independent portfolio work.** At SIEHS I have worked on MEAL inspections, observations, complaints, non-compliance flows, reports, and role-based access. This sample has fictional findings and rules authored for this portfolio. It does not reproduce the organization's application or data.

**Professional context:** That work spans .NET 8, ASP.NET Core MVC/Web API, EF Core, SQL Server, and RDLC reporting. My contributions include approval routing, corrective actions, report filters, Excel exports, and dashboard improvements. This demo narrows the problem to one finding aggregate and its transitions.

## Architecture

```mermaid
flowchart LR
  Client[REST client] --> API[ASP.NET Core endpoints]
  API --> Finding[Finding aggregate]
  Finding --> Rules[Role and state rules]
  Finding --> History[Versioned action history]
  API --> Store[In-memory store]
  Store --> Dashboard[Filtered dashboard projection]
```

| Concern | Implemented choice |
| --- | --- |
| API | ASP.NET Core minimal APIs with string JSON enums |
| Domain | `ComplianceWorkflow.cs` owns transitions and validation |
| Concurrency | One lock per finding during mutation and snapshot reads |
| Reporting | `from`, `to`, and `category` filters; status, severity, overdue counts |
| Persistence | In-memory; resets when the process stops |

```mermaid
stateDiagram-v2
  [*] --> Open
  Open --> Assigned: Reviewer assigns
  Assigned --> CorrectionSubmitted: Action owner submits evidence
  CorrectionSubmitted --> Assigned: Verifier rejects with reason
  CorrectionSubmitted --> Verified: Verifier approves
  Verified --> Closed: Reviewer closes
```

The role supplied in an action is a **workflow demonstration input**, not authenticated authorization. A production service would derive it from an identity provider, persist findings and events in SQL, protect evidence files, and apply row-level permissions.

## Business rules

- A finding needs a category, observation, severity, and future due date.
- Only the expected role can advance each stage.
- Corrective action requires a written note and an evidence reference.
- A verifier may reject the correction only with a reason; it returns to the action owner.
- Closure requires prior verification. Failed actions do not alter the finding or event history.
- Overdue counts exclude closed findings and use the requested dashboard filter.

## Run

```bash
dotnet run
dotnet test tests/QualityCompliance.Tests/QualityCompliance.Tests.csproj
```

Create a fictional finding:

```http
POST /api/findings
Content-Type: application/json

{"category":"Equipment","observation":"Sample checklist item needs review","severity":"Medium","dueAt":"2027-01-30T00:00:00Z"}
```

Use the returned `id`:

```http
POST /api/findings/{id}/actions
Content-Type: application/json

{"action":"Assign","role":"Reviewer","owner":"Demo Team"}
```

Read `GET /api/findings/{id}` for the audit trail and `GET /api/dashboard?from=2026-01-01T00:00:00Z&category=Equipment` for a filtered summary.
