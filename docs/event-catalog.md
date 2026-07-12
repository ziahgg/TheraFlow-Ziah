# Event Catalog

Every cross-module integration point in TheraFlow flows through a domain event. Events are
written to the `shared.outbox_messages` table in the same database transaction as the entity
change that raised them, then relayed to MediatR `INotification` handlers by the outbox
dispatcher background service (poll every 5s, batch of 20). This gives at-least-once delivery
without a distributed transaction.

**Event contracts live in `TheraFlow.Shared.Events.{OwningModule}`, not in the owning module
itself** (e.g. `TheraFlow.Shared.Events.Scheduling.AppointmentScheduled`, published by
`TheraFlow.Scheduling`). A module subscribing to another module's event needs the event's *type*
to implement `MediatR.INotificationHandler<T>` — putting event contracts in Shared, which every
module already references, means a subscriber never needs a project reference to the publishing
module. Only the event *record* (data, no behavior) lives in Shared; the publishing module's
entities, application services, and persistence stay private to that module.

Consumers marked **(planned)** don't have a handler implemented yet — the module that would
own that handler hasn't been built. MediatR silently no-ops a `Publish` with zero registered
handlers, so these events already flow through the outbox today; the handlers will be added
when their owning module is built.

---

## AppointmentScheduled

**Publisher:** `TheraFlow.Scheduling` — raised when a new appointment is successfully booked
(`AppointmentSchedulingService.ScheduleAsync`), after conflict detection and availability
validation both pass.

**Payload** (`TheraFlow.Shared.Events.Scheduling.AppointmentScheduled`):

| Field | Type | Description |
|---|---|---|
| `EventId` | `Guid` | Unique event identifier (also the outbox row's `Id`). |
| `OccurredAt` | `DateTimeOffset` | UTC timestamp the event was raised. |
| `AppointmentId` | `Guid` | The scheduled appointment. |
| `TherapistId` | `Guid` | Owning therapist. |
| `PatientId` | `Guid` | Patient the appointment is for. |
| `StartUtc` | `DateTimeOffset` | Appointment start time (UTC). |
| `EndUtc` | `DateTimeOffset` | Appointment end time (UTC). |

**Consumers:**
- `TheraFlow.ClinicalNotes` — `AppointmentScheduledProjector` upserts a local
  `AppointmentDirectoryEntry` read-model row (`AppointmentId`, `TherapistId`, `PatientId`). This is
  how ClinicalNotes validates "a note can only be created for an appointment that exists and
  belongs to the same therapist" without querying Scheduling's tables directly.
- `TheraFlow.Notifications` — `AppointmentScheduledHandler` logs a simulated booking confirmation.
- `TheraFlow.Audit` — *not* a subscriber to this event. `Appointment` creation is captured by
  `AuditCaptureInterceptor` directly off the EF Core change tracker (it implements
  `IPatientRelatedEntity`), independent of whether this event exists — see
  [ADR-002](adr/ADR-002-audit-strategy.md).

---

## AppointmentCompleted

**Publisher:** `TheraFlow.Scheduling` — raised when a Scheduled appointment transitions to
Completed (`AppointmentSchedulingService.CompleteAsync`).

**Payload** (`TheraFlow.Shared.Events.Scheduling.AppointmentCompleted`): same shape as
`AppointmentScheduled` (`EventId`, `OccurredAt`, `AppointmentId`, `TherapistId`, `PatientId`,
`StartUtc`, `EndUtc`).

**Consumers:**
- `TheraFlow.Billing` — `AppointmentCompletedHandler` creates a Draft invoice at a fixed configured
  session rate (`BillingOptions.SessionRate`), idempotently (a redelivered event does not create a
  second invoice). This is the event flow described in the project brief: Scheduling never calls
  Billing directly. See `docs/event-flow.md` for the full sequence diagram.
- `TheraFlow.Notifications` — `AppointmentCompletedHandler` logs a simulated follow-up reminder.
- `TheraFlow.Audit` — not a subscriber; the `Appointment` status change is captured by the
  interceptor (see above). Note the resulting `Invoice` creation is *not* audited, since it
  happens inside the outbox dispatcher's background scope with no authenticated user to
  attribute it to — a documented gap in [ADR-002](adr/ADR-002-audit-strategy.md).

---

## AppointmentCancelled

**Publisher:** `TheraFlow.Scheduling` — raised when a Scheduled appointment is cancelled
(`AppointmentSchedulingService.CancelAsync`).

**Payload** (`TheraFlow.Shared.Events.Scheduling.AppointmentCancelled`):

| Field | Type | Description |
|---|---|---|
| `EventId` | `Guid` | Unique event identifier. |
| `OccurredAt` | `DateTimeOffset` | UTC timestamp the event was raised. |
| `AppointmentId` | `Guid` | The cancelled appointment. |
| `TherapistId` | `Guid` | Owning therapist. |
| `PatientId` | `Guid` | Patient the appointment was for. |
| `StartUtc` / `EndUtc` | `DateTimeOffset` | The appointment's original time range. |
| `CancellationReason` | `string` | Reason supplied by the caller when cancelling. |

**Consumers:**
- `TheraFlow.Notifications` **(planned)** — logs a simulated cancellation notice.
- `TheraFlow.Billing` **(planned)** — voids any draft invoice tied to this appointment, if one exists.
- `TheraFlow.Audit` — not a subscriber; the `Appointment` status change (Scheduled → Cancelled) is
  captured by `AuditCaptureInterceptor`, same as `AppointmentScheduled`/`AppointmentCompleted`
  above.

---

## TherapistProfileCreated

**Publisher:** `TheraFlow.Scheduling` — raised when an Admin links an existing Identity user to a
new Therapist profile (`TherapistDirectoryService.CreateAsync`).

**Payload** (`TheraFlow.Shared.Events.Scheduling.TherapistProfileCreated`):

| Field | Type | Description |
|---|---|---|
| `EventId` | `Guid` | Unique event identifier. |
| `OccurredAt` | `DateTimeOffset` | UTC timestamp the event was raised. |
| `TherapistId` | `Guid` | The new Therapist's id. |
| `IdentityUserId` | `Guid` | The Identity user (AspNetUsers.Id) this therapist is linked to. |

**Consumers:**
- `TheraFlow.ClinicalNotes` — `TherapistProfileCreatedProjector` upserts a local
  `TherapistDirectoryEntry` read-model row (`TherapistId`, `IdentityUserId`). ClinicalNotes uses
  this to resolve "which therapist is the current user" for authorship/ownership checks, instead
  of querying Scheduling's `therapists` table.

---

## NoteSigned

**Publisher:** `TheraFlow.ClinicalNotes` — raised when a Draft note transitions to Signed
(`ClinicalNoteService.SignAsync`). Deliberately carries no note `Content` — clinical text is
sensitive, and a module reacting to this event (e.g. Audit, Notifications) has no need to see it,
only that a signing occurred.

**Payload** (`TheraFlow.Shared.Events.ClinicalNotes.NoteSigned`):

| Field | Type | Description |
|---|---|---|
| `EventId` | `Guid` | Unique event identifier. |
| `OccurredAt` | `DateTimeOffset` | UTC timestamp the event was raised. |
| `ClinicalNoteId` | `Guid` | The signed note. |
| `AppointmentId` | `Guid` | The appointment the note is for. |
| `TherapistId` | `Guid` | The signing therapist. |
| `PatientId` | `Guid` | The patient the note is about. |
| `SignedAtUtc` | `DateTimeOffset` | When the note was signed. |

**Consumers:**
- `TheraFlow.Audit` — not a subscriber to this event either. `ClinicalNote` doesn't implement
  `IPatientRelatedEntity` (its writes need `Sign`/`Amend` precision a generic interceptor can't
  express), so `ClinicalNoteService.SignAsync` calls `IAuditLogger.LogAsync(AuditAction.Sign, ...)`
  explicitly, synchronously, in the same request — not via this outbox event. See
  [ADR-002](adr/ADR-002-audit-strategy.md).

---

## NoteAmended

**Publisher:** `TheraFlow.ClinicalNotes` — raised when an amendment is appended to a signed note
(`ClinicalNoteService.AmendAsync`). Carries no amendment `Content` or `Reason` for the same
sensitivity reason as `NoteSigned`.

**Payload** (`TheraFlow.Shared.Events.ClinicalNotes.NoteAmended`):

| Field | Type | Description |
|---|---|---|
| `EventId` | `Guid` | Unique event identifier. |
| `OccurredAt` | `DateTimeOffset` | UTC timestamp the event was raised. |
| `ClinicalNoteId` | `Guid` | The note that was amended. |
| `AmendmentId` | `Guid` | The new amendment record. |
| `TherapistId` | `Guid` | The note's owning therapist (not necessarily the amendment's author). |
| `PatientId` | `Guid` | The patient the note is about. |

**Consumers:**
- `TheraFlow.Audit` — not a subscriber; `ClinicalNoteService.AmendAsync` calls
  `IAuditLogger.LogAsync(AuditAction.Amend, ...)` explicitly. See `NoteSigned` above.

---

## InvoiceCreated

**Publisher:** `TheraFlow.Billing` — raised when `AppointmentCompletedHandler` auto-creates a Draft
invoice in response to `AppointmentCompleted`.

**Payload** (`TheraFlow.Shared.Events.Billing.InvoiceCreated`):

| Field | Type | Description |
|---|---|---|
| `EventId` | `Guid` | Unique event identifier. |
| `OccurredAt` | `DateTimeOffset` | UTC timestamp the event was raised. |
| `InvoiceId` | `Guid` | The new Draft invoice. |
| `AppointmentId` | `Guid` | The completed appointment this invoice bills for. |
| `PatientId` | `Guid` | The billed patient. |
| `Amount` | `decimal` | The invoiced amount (the configured fixed session rate at creation time). |

**Consumers:** none currently. Reserved for a future billing-notification or accounting-export
integration; MediatR no-ops a `Publish` with zero handlers, so this event already flows through
the outbox correctly today.

---

## InvoicePaid

**Publisher:** `TheraFlow.Billing` — raised when `Invoice.RecordPayment` brings the sum of
recorded payments to or past the invoice's full amount (`BillingService.RecordPaymentAsync`).

**Payload** (`TheraFlow.Shared.Events.Billing.InvoicePaid`):

| Field | Type | Description |
|---|---|---|
| `EventId` | `Guid` | Unique event identifier. |
| `OccurredAt` | `DateTimeOffset` | UTC timestamp the event was raised. |
| `InvoiceId` | `Guid` | The now-paid invoice. |
| `AppointmentId` | `Guid` | The appointment this invoice billed for. |
| `PatientId` | `Guid` | The billed patient. |
| `Amount` | `decimal` | The invoice's full amount. |
| `PaidAtUtc` | `DateTimeOffset` | When the invoice became fully paid. |

**Consumers:**
- `TheraFlow.Notifications` — `InvoicePaidHandler` logs a simulated payment receipt.
