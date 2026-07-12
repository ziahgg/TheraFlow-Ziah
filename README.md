# TheraFlow

A practice management / EHR mini-application for behavioral health clinics — therapists,
patients, sessions, and billing — built as a portfolio project demonstrating ASP.NET Core,
event-driven modular monolith architecture, EF Core with PostgreSQL, and an Angular frontend.

Three roles, three concerns kept strictly apart:

- **Therapist** — schedules and completes sessions, writes and signs clinical notes.
- **BillingStaff** — manages invoices and payments, can confirm a note *exists* for an
  appointment, but can never read clinical note content — enforced at the API policy layer, the
  application layer, and structurally in the response DTO (there is no `Content` field to leak).
- **Admin** — oversight: reads everything, authors nothing clinical.

## Architecture

One .NET solution, one deployable process, six bounded-context class libraries that never
reference each other — only `TheraFlow.Shared` (event contracts, base types, cross-cutting
abstractions) and, for one module, the ASP.NET Core host that composes them all.

```
┌─────────────────────────────────────────────────────────────────────────┐
│                              TheraFlow.Api                               │
│   controllers · JWT auth · AppDbContext (composes every module schema)   │
│   ExceptionHandlingMiddleware · RequestLoggingMiddleware · OutboxDispatcher│
└───────┬───────────┬───────────────┬───────────────┬───────────────┬─────┘
        │            │               │               │               │
        ▼            ▼               ▼               ▼               ▼
 ┌────────────┐┌──────────────┐┌────────────┐┌──────────────┐┌────────────┐
 │ Scheduling ││ ClinicalNotes││   Billing  ││ Notifications ││   Audit    │
 │ appointments││ notes, sign, ││  invoices, ││ pure event    ││ AuditEntry,│
 │ conflict    ││ amendments   ││  payments  ││ consumer only ││ interceptor│
 │ detection   ││              ││            ││ (no DB, no    ││ + explicit │
 └─────┬──────┘└──────┬───────┘└─────┬──────┘│  controllers) ││ calls      │
       │               │              │       └───────┬──────┘└─────┬──────┘
       │               │              │               │              │
       └───────────────┴──────────────┴───────────────┴──────────────┘
                                       │
                      domain events, via TheraFlow.Shared.Events
                      (Shared holds the *contracts*; each module
                       still owns its own entities/logic privately)
                                       │
                                       ▼
                    shared.outbox_messages  →  OutboxDispatcher (5s poll)
                                       │
                          MediatR.Publish  →  every subscribed handler,
                          across module boundaries, with zero direct
                          module-to-module references

┌─────────────────────────────────────────────────────────────────┐
│                     client/ (Angular 18, standalone)              │
│   core/ (JWT auth, guards, interceptor) · features/ · shared/ui   │
└─────────────────────────────────────────────────────────────────┘
```

Scheduling never calls Billing or Notifications directly — see
[docs/event-flow.md](docs/event-flow.md) for the full sequence diagram of one event
(`AppointmentCompleted`) fanning out to both.

## Screenshots

**Appointment calendar** — week view, conflict detection surfaced inline from the Api's
validation response:

![Calendar](docs/screenshots/calendar.png)

**Session notes** — list with status badges, and a signed note showing the original content
permanently locked with amendments appended below it:

![Session notes list](docs/screenshots/notes-list.png)
![Signed note with amendment](docs/screenshots/note-detail.png)

**Billing dashboard** (BillingStaff view) — invoices are never created here, only advanced
through their lifecycle; notice there is no path to clinical content anywhere in this role's UI:

![Billing dashboard](docs/screenshots/billing.png)

## Quickstart

Prerequisites: [Docker](https://www.docker.com/), [.NET 8 SDK](https://dotnet.microsoft.com/),
[Node.js 20+](https://nodejs.org/) with npm.

```bash
# 1. Database
cp .env.example .env
docker compose up -d

# 2. Backend — applies migrations and seeds one dev user per role on first run
cd src/TheraFlow.Api
dotnet run
# → http://localhost:5289 (Swagger at /swagger in Development)
# → GET /health checks Postgres connectivity

# 3. Frontend, in a second terminal
cd client
npm install
ng serve
# → http://localhost:4200
```

Seeded dev logins (password `P@ssword123!` for all): `therapist@theraflow.dev`,
`admin@theraflow.dev`, `billing@theraflow.dev`. A Therapist's Scheduling profile isn't created
automatically — log in as Admin and `POST /api/scheduling/therapists` to link one before
scheduling appointments as that therapist.

### Running the tests

```bash
dotnet test                    # 92 unit + 13 integration tests, against a throwaway Postgres db
cd client && ng test            # Angular component tests
```

## Documentation

- [docs/event-catalog.md](docs/event-catalog.md) — every domain event: publisher, payload,
  consumers.
- [docs/event-flow.md](docs/event-flow.md) — ASCII sequence diagram tracing `AppointmentCompleted`
  across Scheduling, the outbox, Billing, and Notifications.
- [docs/adr/](docs/adr/) — architecture decisions: modular monolith over microservices
  ([ADR-001](docs/adr/ADR-001-modular-monolith.md)), the audit strategy
  ([ADR-002](docs/adr/ADR-002-audit-strategy.md)), outbox-plus-in-process-dispatch over a message
  broker ([ADR-003](docs/adr/ADR-003-outbox-over-message-broker.md)).
- [docs/nestjs-to-aspnetcore.md](docs/nestjs-to-aspnetcore.md) — a concept-mapping table from
  NestJS to ASP.NET Core, written while building this project.
- [client/README.md](client/README.md) *(Angular CLI default)* and
  [src/TheraFlow.Notifications/README.md](src/TheraFlow.Notifications/README.md) — where a real
  email provider would plug into the Notifications module.

## Scope note

This is a portfolio project built to demonstrate specific skills — not a production EHR. Notably
out of scope or deliberately simplified: no real email/SMS delivery (Notifications logs instead),
no payment gateway integration, no multi-tenancy, no refresh-token/httpOnly-cookie auth flow (the
JWT lives in memory plus a `sessionStorage` copy for reload survival — see
`client/src/app/core/auth/auth.service.ts` for the tradeoff this implies), and the HIPAA-inspired
audit trail is exactly that — inspired by, not a claim of, actual compliance (see ADR-002). Given
real time and a real compliance requirement, those are the first things that would need to change.
