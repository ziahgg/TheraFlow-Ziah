# Event Flow: AppointmentCompleted

This traces one event — `AppointmentCompleted` — from the HTTP request that raises it through
every module that reacts to it, showing exactly where the transactional outbox and the 5-second
poll create an asynchronous boundary between "the appointment is marked Completed" and "an
invoice exists and a reminder was logged." Scheduling never calls Billing or Notifications
directly; both modules find out only because they subscribe to the event.

```
 Client        Scheduling API       shared.outbox_messages      OutboxDispatcher        Billing              Notifications
   │                  │                       │                        │                   │                      │
   │ POST /api/scheduling/appointments/{id}/complete                   │                   │                      │
   ├─────────────────>│                       │                        │                   │                      │
   │                  │ Appointment.Complete()│                        │                   │                      │
   │                  │ (Scheduled -> Completed, in-memory)             │                   │                      │
   │                  │                       │                        │                   │                      │
   │                  │ SaveChangesAsync():                            │                   │                      │
   │                  │  UPDATE appointments SET status='Completed'    │                   │                      │
   │                  │  INSERT outbox_messages(AppointmentCompleted)  │                   │                      │
   │                  │  — one transaction, both rows or neither       │                   │                      │
   │                  ├──────────────────────>│                        │                   │                      │
   │                  │                       │                        │                   │                      │
   │ 200 OK {"status":"Completed"}             │                        │                   │                      │
   │<─────────────────┤                       │                        │                   │                      │
   │                  │                       │                        │                   │                      │
   ┊                  ┊                       ┊   <= 5s later: OutboxDispatcher's PeriodicTimer ticks             ┊
   │                  │                       │                        │                   │                      │
   │                  │                       │ SELECT * FROM outbox_messages              │                      │
   │                  │                       │ WHERE "ProcessedAt" IS NULL                │                      │
   │                  │                       │ ORDER BY "OccurredAt" LIMIT 20              │                      │
   │                  │                       │<───────────────────────┤                   │                      │
   │                  │                       │  ...AppointmentCompleted row...             │                      │
   │                  │                       ├────────────────────────>│                   │                      │
   │                  │                       │                        │                   │                      │
   │                  │                       │                        │ mediator.Publish(AppointmentCompleted)   │
   │                  │                       │                        ├──────────────────>│                      │
   │                  │                       │                        │                   │ AppointmentCompletedHandler.Handle():
   │                  │                       │                        │                   │  invoice already exists
   │                  │                       │                        │                   │  for this appointment?
   │                  │                       │                        │                   │  (idempotency guard — outbox
   │                  │                       │                        │                   │   is at-least-once delivery)
   │                  │                       │                        │                   │  no -> Invoice.CreateDraft(
   │                  │                       │                        │                   │        appointmentId, patientId,
   │                  │                       │                        │                   │        BillingOptions.SessionRate)
   │                  │                       │                        │                   │      db.Invoices.Add(invoice)
   │                  │                       │                        │                   │      db.OutboxMessages.Add(
   │                  │                       │                        │                   │        InvoiceCreated)
   │                  │                       │                        │                   │      (staged, NOT saved yet —
   │                  │                       │                        │                   │       same DbContext/scope as
   │                  │                       │                        │                   │       the dispatcher below)
   │                  │                       │                        │<──────────────────┤ returns
   │                  │                       │                        │                   │                      │
   │                  │                       │                        │ mediator.Publish(AppointmentCompleted) — same call,
   │                  │                       │                        │ next handler in the pipeline             │
   │                  │                       │                        ├──────────────────────────────────────────>│
   │                  │                       │                        │                   │ AppointmentCompletedHandler.Handle():
   │                  │                       │                        │                   │  logger.LogInformation(
   │                  │                       │                        │                   │    "[NOTIFICATION] Follow-up
   │                  │                       │                        │                   │     reminder — appointmentId=…
   │                  │                       │                        │                   │     patientId=… therapistId=…")
   │                  │                       │                        │<──────────────────────────────────────────┤ returns
   │                  │                       │                        │                   │                      │
   │                  │                       │ message.ProcessedAt = now()                │                      │
   │                  │                       │ SaveChangesAsync():                        │                      │
   │                  │                       │  UPDATE outbox_messages SET ProcessedAt=…  (the AppointmentCompleted row)
   │                  │                       │  INSERT invoices (Draft, Amount=SessionRate)                      │
   │                  │                       │  INSERT outbox_messages(InvoiceCreated)     — all ONE SaveChangesAsync,
   │                  │                       │                                               one transaction     │
   │                  │                       │<───────────────────────┤                   │                      │
   │                  │                       │                        │                   │                      │
   ┊                  ┊                       ┊   <= 5s later: next poll tick               ┊                      ┊
   │                  │                       │ SELECT unprocessed -> InvoiceCreated row    │                      │
   │                  │                       │<───────────────────────┤                   │                      │
   │                  │                       │                        │ mediator.Publish(InvoiceCreated)         │
   │                  │                       │                        │  no handlers registered today — no-op    │
   │                  │                       │ message.ProcessedAt = now(), SaveChangesAsync()                   │
   │                  │                       │<───────────────────────┤                   │                      │
```

## What this shows

- **Scheduling never references Billing or Notifications.** `AppointmentSchedulingService` only
  ever adds an `AppointmentCompleted` row to `shared.outbox_messages` in the same transaction as
  the status update — that's the entire extent of its involvement. `AppointmentCompletedHandler`
  (Billing) and `AppointmentCompletedHandler` (Notifications) exist only in their own modules;
  Scheduling's assembly contains no reference to either.
- **The 200 OK response does not mean the invoice exists yet.** Between "appointment marked
  Completed" and "Billing/Notifications have reacted" there is an outbox-dispatcher poll gap of
  up to 5 seconds — this is the real cost (and the real guarantee) of using an outbox instead of
  publishing in-process at request time: the caller gets a fast, durable response, and the fan-out
  happens reliably but asynchronously. `BillingChainTests` in the integration suite polls for the
  invoice to appear rather than asserting it's there immediately, for exactly this reason.
- **Both handlers for `AppointmentCompleted` run inside the same `mediator.Publish` call**,
  invoked once per dispatcher tick — MediatR's default publisher awaits each registered handler
  in turn. Billing writing a new `InvoiceCreated` outbox row is *staged*, not committed, until the
  dispatcher's own `SaveChangesAsync()` runs afterward — so the new invoice, the new outbox row,
  and the "processed" mark on the original message all land in one transaction.
- **`InvoiceCreated` itself flows through the outbox exactly like any other event**, even though
  no module subscribes to it yet — MediatR no-ops a `Publish` with zero handlers, so nothing
  breaks; a future module can start consuming it without touching Billing's code. See
  `docs/event-catalog.md` for the full event list, including `InvoicePaid`, which follows this
  same shape one hop later (Billing → outbox → Notifications' `InvoicePaidHandler`) when a payment
  is recorded through `/api/billing`.
