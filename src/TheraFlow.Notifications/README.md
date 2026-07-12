# TheraFlow.Notifications

Pure event consumer. This module has no controllers, no DbContext, and no persistence of its
own — it exists only to react to domain events published by other modules (Scheduling, Billing)
and simulate sending a notification.

## Handlers

| Handler | Reacts to | Simulates |
|---|---|---|
| `AppointmentScheduledHandler` | `AppointmentScheduled` (Scheduling) | Booking confirmation |
| `AppointmentCompletedHandler` | `AppointmentCompleted` (Scheduling) | Follow-up reminder |
| `InvoicePaidHandler` | `InvoicePaid` (Billing) | Payment receipt |

Each handler logs a clearly formatted `[NOTIFICATION] ...` line via `ILogger` instead of actually
sending anything.

## Where a real email provider plugs in

Each handler's `Handle` method is the integration point. To send real email, replace the
`logger.LogInformation(...)` call with a call to an `IEmailSender` (or similar) abstraction —
e.g. wrapping SendGrid, Amazon SES, or Postmark — injected via the constructor the same way
`ILogger<T>` is today. The event payload already carries everything a template would need
(patient/therapist/appointment identifiers, amounts, timestamps); resolving those identifiers to
an actual email address would be the sender implementation's job, not this module's — Notifications
still wouldn't need to know anything about Scheduling's or Billing's internal data models, only
the event contracts in `TheraFlow.Shared.Events`.
