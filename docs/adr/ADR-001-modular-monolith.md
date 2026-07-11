# ADR-001: Modular Monolith over Microservices

## Status

Accepted

## Context

TheraFlow is a practice management / EHR system for behavioral health clinics, covering
scheduling, clinical notes, billing, notifications, and audit logging. It is built and
maintained by a single developer as a portfolio project demonstrating ASP.NET Core, EF Core,
event-driven design, and SOA principles to prospective employers.

The domain naturally decomposes into bounded contexts (Scheduling, ClinicalNotes, Billing,
Notifications, Audit) that could each be built as an independently deployable microservice
communicating over a network (HTTP/gRPC/message broker). The alternative is a single deployable
process internally divided into modules that communicate through in-process events.

## Decision

TheraFlow is built as a **modular monolith**: one ASP.NET Core solution, one deployable process
(`TheraFlow.Api`), with each bounded context implemented as its own class library project
(`TheraFlow.Scheduling`, `TheraFlow.ClinicalNotes`, `TheraFlow.Billing`, `TheraFlow.Notifications`,
`TheraFlow.Audit`). Modules never reference each other directly — the only project reference
each module takes is `TheraFlow.Shared`. Cross-module communication happens exclusively through
domain events published via MediatR (backed by a transactional outbox for reliable delivery),
the same integration pattern a microservices architecture would use over a message broker.

## Rationale

- **Team size of one.** Microservices earn their cost when they let independent teams deploy on
  independent schedules. With a single developer, there are no team boundaries to protect and no
  parallel-deployment need to justify the operational overhead of N services.
- **Deployment simplicity.** One process, one connection pool, one CI pipeline, one set of logs.
  No service discovery, no distributed tracing infrastructure, no inter-service auth, no network
  partition handling — all real problems microservices introduce that add no value at this scale.
- **Module boundaries are still enforced, just at compile time instead of over the network.**
  Project references act as a compiler-checked boundary: `TheraFlow.Billing` physically cannot
  call into `TheraFlow.Scheduling`'s internals because there is no reference to compile against.
  The only sanctioned channel is `IDomainEvent` handlers dispatched through MediatR, which is
  exactly the interaction shape (asynchronous, event-based, no shared mutable state) a real
  microservices split would require — so the discipline transfers directly.
- **Single physical database, per-module schema.** Each module owns its own schema area within
  one PostgreSQL database. This keeps operational overhead low (one database to provision, back
  up, and migrate) while still preventing modules from silently coupling through shared tables.
- **Demonstrates SOA principles without paying their cost prematurely.** The goal for this
  portfolio project is to show understanding of service boundaries, event-driven integration, and
  eventual consistency — not to prove out a distributed systems deployment. A modular monolith
  demonstrates the design thinking; it just doesn't ship it over a network.
- **Easy future extraction.** Because modules already communicate only through domain events and
  own their own schema, promoting any one module (e.g., `TheraFlow.Notifications`, which is
  already a pure event consumer) to a standalone service later is a deployment change, not a
  redesign: swap the in-process MediatR dispatch for a message broker subscription, point the
  module at its own database, and stand up its own host. The module's internal code and its
  event contracts do not need to change.

## Consequences

- All modules run in the same process and fail together — there is no isolation between a bug in
  `TheraFlow.Billing` and the rest of the system. Acceptable at this scale; would need
  reassessment before this became a multi-team, high-availability product.
- Cross-module transactions are not possible (and not attempted) — consistency between modules is
  eventual, achieved via the outbox and domain events, matching how a real microservices system
  would have to behave anyway.
- Scaling is all-or-nothing: the whole API scales as one unit. Not a concern at this project's
  scale, but a real cost if traffic ever demanded it.
- Enforcement of "no cross-module calls" relies on project-reference discipline (`Api` → modules,
  modules → `Shared` only) rather than a hard network boundary. A reviewer must catch an
  accidental reference; there's no runtime enforcement beyond the compiler.
