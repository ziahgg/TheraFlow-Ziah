# ADR-003: Transactional Outbox + In-Process Dispatch over a Message Broker

## Status

Accepted

## Context

TheraFlow's modules communicate exclusively through domain events (ADR-001): Scheduling
publishes `AppointmentCompleted`, Billing and Notifications react to it, and so on across five
modules and (as of this phase) eight event types. Something has to move an event from "the
publishing module wrote it" to "every subscribing module has seen it," reliably, without a
distributed transaction spanning the database and whatever carries the event.

The two live options at this scale were:

1. **A real message broker** (Kafka, RabbitMQ, Azure Service Bus, ...): the entity that changed
   is saved to Postgres, then a message is published to the broker, consumed by each subscribing
   module (possibly in a separate process), and acknowledged.
2. **A transactional outbox with in-process dispatch** (what TheraFlow does today): the entity
   change and an `OutboxMessage` row land in the *same* Postgres transaction; a background
   `IHostedService` inside the same ASP.NET Core process polls the outbox table every 5 seconds,
   deserializes each unprocessed row, and calls `MediatR.Publish` in-process.

## Decision

TheraFlow uses the transactional outbox with in-process MediatR dispatch, not a message broker.

## Rationale

- **The dual-write problem is what actually needs solving here, not fan-out at scale.** The hard
  part of "publish an event when data changes" is guaranteeing the event is recorded *if and only
  if* the change committed — you cannot atomically write to Postgres and publish to Kafka/RabbitMQ
  in one transaction; either could succeed while the other fails. The outbox solves this by making
  the event write part of the *same* ACID transaction as the entity change (`AppointmentSchedulingService`
  adds both the `Appointment` update and the `OutboxMessage` row to one `DbContext`, one
  `SaveChangesAsync`). A message broker doesn't remove this problem — a serious broker-based design
  still needs an outbox (or a change-data-capture pipe like Debezium) in front of it for the same
  reason. Adding a broker here would mean *outbox AND broker*, not outbox *replaced by* broker.
- **One process, one deployable, one database — matching ADR-001.** TheraFlow is a modular
  monolith on purpose: no team boundaries to protect, no independent-deployment need. A message
  broker earns its keep when consumers run in genuinely separate processes/services that need to
  scale or deploy independently. Every consumer here (Billing, Notifications, ClinicalNotes'
  projectors) runs in the same process as the publisher. Introducing Kafka or RabbitMQ would add a
  new piece of infrastructure to provision, secure, and operate (topics/queues/exchanges, consumer
  groups, broker credentials, a Docker Compose service, retry/DLQ configuration) to solve a
  cross-process problem TheraFlow doesn't have.
- **Ordering and exactly-what-happened debugging stay simple.** Every event this system has ever
  published is a row in `shared.outbox_messages` — `SELECT * FROM shared.outbox_messages ORDER BY
  "OccurredAt"` is the entire event log, queryable with SQL, no broker admin UI or CLI required.
  That's how every integration test in this project (e.g. `SchedulingApiTests`,
  `BillingChainTests`) verifies event delivery today.
- **At-least-once delivery, deliberately.** The dispatcher only marks a message `ProcessedAt` after
  `MediatR.Publish` returns without throwing; a message that fails mid-dispatch is retried on the
  next 5-second poll. Every handler that mutates state in response to an event is written
  idempotently for exactly this reason (`AppointmentScheduledProjector`, `TherapistProfileCreatedProjector`,
  `Billing.AppointmentCompletedHandler` all check "does this already exist" before writing) — the
  same idempotency discipline a Kafka consumer group would need, so nothing about this choice is
  throwaway practice.
- **What we deliberately did not build:** true parallelism across consumers (today's dispatcher
  processes one message at a time, sequentially, in a single background loop), back-pressure /
  rate limiting, a dead-letter queue (a permanently-failing message retries forever — see the
  outbox dispatcher's own doc comment), and horizontal scaling of the dispatcher itself (running
  two Api instances means two dispatchers racing over the same outbox table with no claim/lease
  mechanism — fine at this scale, a real problem at higher throughput or with multiple instances).
  A message broker gets some of this for free; the outbox does not, and doesn't need to yet.

## Migration path to a real broker

The design was chosen so this is a localized change, not a rewrite, if TheraFlow ever needed it:

1. **Event contracts don't change.** `TheraFlow.Shared.Events.*` records are already
   broker-agnostic — they're JSON-serializable data with no dependency on MediatR, EF Core, or
   anything outbox-specific. The same `AppointmentCompleted` record could be the payload of a
   Kafka message with zero changes to the type itself.
2. **Replace the dispatcher, not the publishers.** Every module already writes to the outbox via
   `OutboxMessageFactory.Create(...)` + `db.OutboxMessages.Add(...)` inside its own transaction —
   that part is correct forever, broker or not. Only `OutboxDispatcherService` would change: instead
   of calling `mediator.Publish(event)` in-process, it would publish the serialized payload to a
   topic/queue named after the event type. This is the well-known **transactional outbox +
   relay** pattern — the outbox table stays, only what reads it changes.
3. **Consumers move to real subscriptions.** Each module's `INotificationHandler<T>`
   implementations become message consumers (a Kafka consumer group per module, or a
   RabbitMQ queue bound to the relevant routing keys) instead of MediatR handlers. The handler
   *bodies* — idempotency check, then business logic — don't need to change; only the plumbing that
   invokes them does.
4. **The natural first candidate to extract is `TheraFlow.Notifications`.** It's already a pure
   event consumer with no database of its own (see its README) and no controllers — promoting it
   to a standalone service is a deployment change (point it at the broker, give it its own host),
   not a code change, exactly as ADR-001 anticipated for any module built this way.
5. **What would force this migration:** genuinely independent scaling needs (Notifications getting
   hammered independent of the rest of the app), a real multi-team org where Billing and
   Scheduling are owned and deployed by different teams, or throughput that outgrows a single
   dispatcher polling every 5 seconds. None of those apply to this project today.

## Consequences

- Event delivery latency is bounded by the poll interval (currently 5 seconds), not near-instant
  as pub/sub over a broker would be. Every test that depends on event delivery
  (`SchedulingApiTests`, `ClinicalNotesApiTests`, `BillingChainTests`, `AuditApiTests`) accounts
  for this by polling for the expected side effect rather than asserting it's present immediately.
- No cross-process durability beyond Postgres itself — if the Api process is down, no events
  dispatch, but none are lost either (they sit in the outbox table until the process comes back
  and the dispatcher resumes polling).
- Scaling the Api process horizontally without further work would mean multiple dispatchers
  competing for the same outbox rows — acceptable today, a real constraint before this project
  could run more than one instance.
