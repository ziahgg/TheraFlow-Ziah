# ADR-002: Audit Strategy — Interceptor + Explicit Calls

## Status

Accepted

## Context

TheraFlow needs a record of who accessed or changed patient data, when, and how — the `Audit`
module named in the original architecture ("records every read and write of patient data: who,
when, what, action"). This design is **inspired by HIPAA's audit control requirements
(45 CFR § 164.312(b))**, which call for hardware, software, and procedural mechanisms that record
and examine activity in systems containing PHI. TheraFlow is a portfolio project and **this is not
a claim of HIPAA compliance** — there is no Business Associate Agreement, no breach-notification
process, no access-review procedure, and several capture gaps documented below that a real
compliance program would have to close. The goal here is to demonstrate the engineering pattern a
compliance-grade audit trail is built from, not to certify one.

## Decision

Audit capture is split across two deliberately different mechanisms, because a single mechanism
can't serve both jobs well:

### 1. Automatic capture — EF Core `SaveChangesInterceptor`

`TheraFlow.Api.Audit.AuditCaptureInterceptor` inspects every tracked entity on each `SaveChanges`
call. Any entity implementing `TheraFlow.Shared.Audit.IPatientRelatedEntity` (currently
`Scheduling.Patient`, `Scheduling.Appointment`, `Billing.Invoice`) gets an `AuditEntry` row for
free — `EntityState.Added` → `Create`, `Modified` → `Update`, `Deleted` → `Delete` — without any
module remembering to call anything. This is the right tool for **generic, mechanical CUD**: it
can't be forgotten, and it can't drift out of sync with the entity as new write paths are added.

**Timing matters.** The interceptor captures *what changed* in `SavingChangesAsync` (before the
real save, while the `ChangeTracker` still has original/modified values) but *persists* those rows
in `SavedChangesAsync` (after the real save has already committed successfully), as a second,
separately-wrapped `SaveChangesAsync` call on the same `DbContext`. This is deliberate:

> Audit writes must not break the main operation if they fail — log the failure but do not throw.

If the interceptor wrote audit rows in the *same* transaction as the entity change, an audit-write
failure (e.g. an audit-table constraint violation, a transient connection blip) would roll back a
Patient create that had nothing wrong with it. Splitting Saving/Saved means the audited operation
is durably committed *before* the audit write is even attempted — a failure there is caught,
logged via `ILogger`, and swallowed. The tradeoff is the inverse of atomicity: it is theoretically
possible for an entity change to commit with no corresponding audit row, if the second
`SaveChangesAsync` fails. That's the accepted cost of the "never break the caller" requirement.

**Where it lives, and why.** The interceptor needs to know *who* is making the request, which
means depending on `IHttpContextAccessor` — a hosting concern. Rather than pull that dependency
into `TheraFlow.Audit` (which every other module treats as framework-agnostic, consistent with
Shared/Scheduling/ClinicalNotes/Billing), the interceptor lives in `TheraFlow.Api`, the same place
`ExceptionHandlingMiddleware` and `OutboxDispatcherService` already live. `TheraFlow.Audit` itself
owns only the `AuditEntry` entity, the `IAuditDbContext` abstraction, and the explicit-call logger
— no ASP.NET Core dependency at all. It's registered **Scoped** (via the `AddDbContext(sp, ...)`
overload), so each request gets its own interceptor instance and per-request state (which entities
changed, captured between the two hooks) is safely an instance field — no static shared state, no
locking.

### 2. Explicit calls — `IAuditLogger`

Two things the interceptor structurally cannot do:

- **Reads.** `SaveChangesInterceptor` only fires on writes; there is no EF Core hook for "this
  entity was queried." Read auditing has to happen at the point a service actually loads the data
  — `ClinicalNoteService.GetAsync`/`GetMetadataByAppointmentAsync` and
  `PatientDirectoryService.GetAsync` each call `IAuditLogger.LogAsync(AuditAction.Read, ...)`
  explicitly, right after the ownership/authorization check passes and before returning data to
  the caller.
- **Precise action semantics.** `ClinicalNote`'s writes are *not* covered by the interceptor even
  though `Modified` would fire for them — a generic "Update" is the wrong label for "the therapist
  signed this note" or "an amendment was appended." `ClinicalNoteService` calls
  `IAuditLogger.LogAsync` explicitly with `AuditAction.Create` / `Update` / `Sign` / `Amend` at
  each of those points instead, so the audit trail says what actually happened, not just that a
  row changed.

`TheraFlow.Audit.Application.AuditLogger` (the concrete `IAuditLogger`) applies the same
never-throw discipline as the interceptor: it wraps its own `SaveChangesAsync` in try/catch and
logs failures via `ILogger` rather than propagating them.

**Action filter vs. explicit calls.** An `IAsyncActionFilter` was considered for the read-audit
case — it would centralize the "log a read" concern outside every service method. It was rejected
because a filter only sees the HTTP request/response shape (route values, the serialized response
body), not the loaded domain entity — it would need to re-parse the response or make a second
query to learn the `PatientId`, duplicating work the service already did. An explicit call at the
point the entity is already in hand is simpler and cannot drift out of sync with what was actually
returned.

## What is captured

| Mechanism | Entities / actions |
|---|---|
| Interceptor (automatic) | `Patient`: Create, Update, Delete. `Appointment`: Create, Update (reschedule/complete/cancel/no-show — no Delete, appointments are never hard-deleted). `Invoice`: Create, Update (submit/mark-overdue/record-payment — no Delete). |
| Explicit (`IAuditLogger`) | `ClinicalNote`: Create, Update, Sign, Amend, Read (content and metadata reads, distinguished via `Metadata: {"scope":"content"\|"metadata"}`). `Patient`: Read. |

## What is *not* captured (accepted gaps)

- **Bulk list reads** (`ClinicalNoteService.ListAsync`, `PatientDirectoryService.ListAsync`) are
  not audited — only single-record reads are. Logging once per item in a list response would be
  high-volume and low-signal; this mirrors a real system's likely choice to audit "who pulled up
  this specific chart" rather than "who ran a search."
- **Changes made outside an HTTP request have no attributable user.** `AuditCaptureInterceptor`
  checks `HttpContext.User.Identity.IsAuthenticated` and returns no entries if there's no request
  in flight — e.g. `IdentitySeeder` at startup, EF Core migrations (which use a standalone
  `DbContext` with no interceptor attached at all), and, notably, **the outbox dispatcher's
  background scope**. This means `Billing.AppointmentCompletedHandler` auto-creating a Draft
  invoice is *not* captured by the interceptor — there is no "current user" for a background
  process reacting to an event. A production system would attribute such changes to a system
  principal (e.g. `UserId = Guid.Empty`, role `"System"`) rather than silently skipping them; this
  is left as a known limitation for this portfolio scope.
- **`NoteAmendment` and `PaymentRecord`** (child records of `ClinicalNote` and `Invoice`) don't
  implement `IPatientRelatedEntity` themselves — they're audited as part of their parent action
  (`Amend` covers the amendment; invoice payment audit is not yet wired at all, another accepted
  gap for this phase).
- **Metadata never contains clinical text.** For `Update`, the interceptor records which
  *property names* changed (`["Content"]`), never the values — so an audit row can prove *that* a
  note's content changed without itself becoming a second copy of PHI that needs the same
  protection as the original.

## Consequences

- Two capture mechanisms means two places to look when reasoning about what's audited for a given
  entity — mitigated by this ADR and by each service's own doc comments pointing back to it.
  The mechanical rule of thumb: implements `IPatientRelatedEntity` → interceptor; anything else
  needing an audit trail → explicit call.
- The audit table can grow account for every read of every note and patient record — no retention
  or archival policy exists yet; `AuditQueryService` caps result sets at 500 rows per query as an
  operational safeguard, not a real pagination or retention strategy.
- `/api/audit` is Admin-only, filterable by patient, user, date range, and action
  (`GET /api/audit?patientId=&userId=&fromUtc=&toUtc=&action=`) — read access to the audit trail
  itself is exactly as restricted as the compliance framing implies it should be.
