# VehicleFlow

A full-stack, event-driven vehicle booking platform using React, TypeScript, ASP.NET Core, SQL Server, Apache Kafka, and SignalR.

This monorepo brings together the frontend, backend services, infrastructure, and tests. It is designed to explore reliable booking workflows, live dashboards, stream processing, scalable consumers, and multi-broker KRaft clusters.

## Project status

**In development.** The .NET 11 Booking API foundation and a basic health controller are present. The frontend folder is a placeholder. Database integration, Kafka, authentication, business workflows, analytics, and live updates are planned, not implemented yet. The latest health endpoint has been reviewed in source; its live response still needs verification.

## Repository layout

```text
VehicleFlow/
|-- VehicleFlow.slnx
|-- VehicleFlow.Booking.Api/     # Existing ASP.NET Core backend
|   |-- Controllers/
|   |   `-- HealthController.cs
|   `-- Program.cs
|-- VehicleFlow.Web/                  # React + TypeScript placeholder
|   `-- .gitkeep
|-- .gitignore
|-- LICENSE
`-- README.md
```

Git does not track empty directories; `VehicleFlow.Web/.gitkeep` preserves the frontend folder until the application is created. The existing backend location is retained so the Visual Studio solution continues to resolve its project.

## Planned capabilities

- Customer, driver, vehicle, and booking management.
- Assignment, trip progression, cancellation, and scheduling conflict protection.
- Tenant isolation and role-based access.
- A consumer-built dispatch board, persisted in-app notifications, and trip invoices.
- Live dashboard updates using SignalR, following an initial polling implementation.
- Stream-processing analytics, including time-windowed summaries.
- Multiple consumer groups and multiple instances within a group.
- Multi-broker Kafka replication and KRaft controller failure experiments.
- Diagnostics for outbox backlog, retries, duplicate handling, and dead-letter recovery.

Invoices are application records, not card charges. External SMS/email, payment processing, and live GPS tracking are outside the initial implementation.

## Technology stack

| Area | Technology |
|---|---|
| Frontend | React and TypeScript (planned) |
| Backend | ASP.NET Core on .NET 11 |
| Persistence | SQL Server and Entity Framework Core (planned) |
| Event broker | Apache Kafka in KRaft mode (planned) |
| Kafka client | Confluent.Kafka (planned) |
| Live UI updates | ASP.NET Core SignalR (planned) |
| Stream analytics | Evaluate Streamiz.Kafka.Net |
| Local infrastructure | Docker Compose (planned) |
| Testing | xUnit, real-infrastructure integration tests, and Playwright (planned) |

Confluent.Kafka communicates with the Apache Kafka broker; no Confluent Cloud account is required. Streamiz is a community .NET library inspired by Kafka Streams, not an official Apache .NET edition. Apache's Kafka Streams library runs on the JVM. Compatibility and recovery behaviour will be verified before selecting analytics dependencies.

## Intended architecture

```mermaid
flowchart TD
    UI[React frontend] --> API[Booking API]
    API --> DB[(Booking database and outbox)]
    DB --> PUB[Outbox publisher]
    PUB --> K[Apache Kafka]
    K --> D[Dispatch consumer group]
    K --> N[Notification consumer group]
    K --> B[Billing consumer group]
    D --> DD[(Dispatch database)]
    N --> ND[(Notification database)]
    B --> BD[(Billing database)]
    DD --> READ[Dispatch read API]
    READ --> UI
    D -. Planned live updates .-> HUB[SignalR]
    HUB -.-> UI
    K -. Planned analytics .-> A[Stream processor]
    A --> OUT[Analytics output topic]
```

The Booking API validates commands and saves business changes with their outbox events in one database transaction. A publisher sends committed events to Kafka. Each consumer service owns a separate database and consumer group. Instances of the same service share its database and distribute assigned partitions within the group.

The frontend uses authenticated APIs rather than direct Kafka or database connections. Polling initially refreshes the dispatch view; SignalR later pushes updates. API reads provide current state after reconnecting.

## Reliability goals

- Atomic booking and outbox persistence.
- Publishing retries and recovery from broker outages.
- Inbox deduplication and business uniqueness constraints.
- Offset advancement after durable processing or durable recovery handoff.
- Per-booking ordering, optimistic concurrency, and safe assignment reservations.
- Bounded retries, durable dead letters, and controlled service-specific replay.
- Observable eventual consistency and repeatable failure tests.

The design uses at-least-once delivery with duplicate-resistant effects, not a blanket end-to-end exactly-once guarantee.

## Development roadmap

1. Establish the API foundation, SQL Server container, migrations, and health checks.
2. Implement authentication, tenancy, resource management, and booking rules.
3. Add a transactional outbox and ordered Kafka publishing.
4. Implement Dispatch, Notifications, and Billing with independent storage and inbox protection.
5. Build the React frontend with polling and honest pending/error states.
6. Verify crashes, duplicates, outages, consumer scaling, and dead-letter recovery.
7. Add CI, operations documentation, and reproducible verification evidence.
8. Extend the dashboard with SignalR and evaluate stream analytics.
9. Add a separate multi-broker KRaft configuration and replication/failover tests.

Start with one Kafka broker/controller. The later local cluster will use separately configured containers, node identities, listeners, and persistent volumes. Multiple containers on one laptop enable node-failure experiments but do not protect against laptop failure.

## Run the current API

Prerequisite: a compatible .NET 11 SDK. For Visual Studio, use a version supporting .NET 11.

From the repository root:

```powershell
dotnet restore VehicleFlow.slnx
dotnet build VehicleFlow.slnx
dotnet run --project VehicleFlow.Booking.Api --launch-profile https
```

With the checked-in launch profile, request:

```http
GET https://localhost:7051/health
```

Expected response:

```json
{
  "service": "VehicleFlow.Booking.Api",
  "status": "Healthy"
}
```

This is a liveness response, not a database or Kafka readiness check. For local HTTPS, trust the development certificate if needed using `dotnet dev-certs https --trust`.

The full Compose environment and frontend startup commands will be documented once implemented and verified. SQL Server will run in Docker; SSMS can connect through its published local port. No automated test suite is present yet.

## Configuration and credentials

Keep `.env`, local overrides, and credentials out of Git. Commit placeholder examples when configuration is added. Build output, Visual Studio state, and frontend dependencies are excluded by `.gitignore`. Use synthetic data and development-only accounts.

## License

See [LICENSE](LICENSE) for the Apache License 2.0 terms.
