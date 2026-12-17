# VehicleFlow

A full-stack, event-driven vehicle booking platform using ASP.NET Core, SQL Server, and a planned React/TypeScript frontend with Apache Kafka and SignalR.

This monorepo is designed for reliable booking workflows, live dashboards, stream processing, scalable consumers, and multi-broker KRaft experiments. Implementation starts with the Booking API and adds the other services in stages.

## Project status

**In development.** The following are implemented in source:

- .NET 11 Booking API with OpenAPI and health endpoints.
- SQL Server in Docker Compose, EF Core configuration, and migrations.
- Two seeded tenants; customer creation, lookup, and listing scoped by tenant.
- Booking creation, lookup, and paginated listing scoped by tenant.
- Booking validation for UTC planned times, positive fares, and supported currency (NZD).
- Database constraints for valid planned intervals, positive fares, and same-tenant customer references.
- SQL Server row versions for optimistic concurrency; booking state transitions are not implemented yet.
- Transactional outbox persistence: a new booking and its `BookingCreated` event are saved by one EF Core `SaveChangesAsync` call, atomically in SQL Server.

- A single KRaft broker, topic initialization and a background outbox publisher with SQL session locking and retries.

Apply the checked-in migrations to enable these tables in a local database. Existing bookings are not backfilled with creation events.

**Dispatch consumer** handles BookingCreated v1. One EF Core save writes DispatchBookings and InboxMessages atomically. The primary key (ConsumerName, TenantId, EventId) prevents duplicate processing. The worker commits the next Kafka offset after SQL succeeds or a replay matches the inbox. Unsupported messages and failed writes remain uncommitted. The worker rejoins after five seconds, so a persistent failure can stall the worker until corrected.

For a fresh environment, provision a separate VehicleFlowDispatch database. Configure ConnectionStrings:DefaultConnection in Dispatch user secrets. Apply InitialDispatch with an account authorized to migrate that database (Update-Database -Project VehicleFlow.Dispatch.Api -StartupProject VehicleFlow.Dispatch.Api). The runtime login only needs SELECT and INSERT on both tables. Run Dispatch in Development with SQL and Kafka running.

**Not implemented yet:** authentication, tenant-membership authorization, driver/vehicle management, booking transitions, command idempotency, Dispatch read API, other consumers, frontend, SignalR, and analytics. The frontend folder is a placeholder. The current tenant route parameter selects data; it is not proof that the caller is authorized to access that tenant.

## Repository layout

```text
VehicleFlow/
|-- VehicleFlow.slnx
|-- compose.yaml                      # SQL Server, Kafka and topic setup
|-- docs/diagrams/                    # Editable Mermaid walkthroughs
|-- VehicleFlow.Booking.Api/
|   |-- Controllers/                  # Health, tenants, customers, bookings
|   |-- Data/                         # BookingDbContext and mappings
|   |-- Dtos/                         # Request validation and API responses
|   |-- Entities/                     # Tenant, Customer, Booking, OutboxMessage
|   |-- Events/                       # Booking event envelope and data contract
|   |-- Migrations/
|   |-- VehicleFlow.Booking.Api.http   # Manual endpoint examples
|   `-- Program.cs
|-- VehicleFlow.Kafka.IntegrationTests/ # Isolated producer retry tests
|-- VehicleFlow.Web/                  # React + TypeScript placeholder
|   `-- .gitkeep
|-- .gitignore
|-- LICENSE
`-- README.md
```

Git does not track empty directories; `.gitkeep` preserves the frontend folder until the application is created.

## Technology stack

| Area | Technology and status |
|---|---|
| Backend | ASP.NET Core on .NET 11 |
| Persistence | SQL Server 2022 and Entity Framework Core |
| Local infrastructure | Docker Compose for SQL Server and Kafka |
| Frontend | React and TypeScript (planned) |
| Event broker | Apache Kafka in KRaft mode |
| Kafka client | Confluent.Kafka |
| Live UI updates | ASP.NET Core SignalR (planned, after polling) |
| Stream analytics | Evaluate Streamiz.Kafka.Net (not selected or installed) |
| Automated testing | xUnit Kafka integration tests and planned Playwright tests |

The Confluent client can communicate with Apache Kafka; a Confluent Cloud account is not part of this design. Streamiz is a community .NET implementation inspired by Kafka Streams. Apache's Kafka Streams library runs on the JVM. Analytics dependencies will be evaluated separately.

## Diagram guide

These editable Mermaid diagrams follow a booking from API startup to the planned dashboard. Each page includes a reading note. The full system overview follows the guide. Diagrams 12 through 16 cover routing and future scaling experiments.

1. [API startup](docs/diagrams/01-startup.md) — Follow Program.cs from service registration to the first HTTP request.
2. [Concurrent requests](docs/diagrams/02-requests.md) — See how two bookings stay separate when threads switch.
3. [Request state and memory](docs/diagrams/03-memory.md) — Trace each booking reference from the thread pool to the managed heap.
4. [Booking and outbox](docs/diagrams/04-booking.md) — Follow a booking from the controller to the SQL commit and Kafka.
5. [Worker and producer lifetimes](docs/diagrams/05-scope.md) — See what gets created on each poll and what stays alive.
6. [Lock and retry cycle](docs/diagrams/06-poll.md) — Learn how workers coordinate and why the oldest pending event can delay later ones.
7. [Shutdown and cancellation](docs/diagrams/07-shutdown.md) — Follow the pre-send guard, the grace period and both possible SQL outcomes.
8. [Redelivery and the transactional inbox](docs/diagrams/08-duplicates.md) — See why a successful Kafka send can still produce a duplicate.
9. [Partitions and broker failover](docs/diagrams/09-cluster.md) — Compare the local broker with a future three-node KRaft experiment.
10. [Consumer groups and the live dashboard](docs/diagrams/10-dashboard.md) — Trace planned downstream work through Dispatch to the browser.

11. [Kafka outage and recovery](docs/diagrams/11-recovery.md)
12. [From message key to partition](docs/diagrams/12-routing.md)
13. [Scaling a consumer group](docs/diagrams/13-scaling.md)
14. [Changing the partition count](docs/diagrams/14-expansion.md)
15. [Controlled partition expansion](docs/diagrams/15-cutover.md)
16. [Handling out-of-order events](docs/diagrams/16-versions.md)
17. [Producer idempotence and a lost acknowledgement](docs/diagrams/17-idempotence.md)
18. [Inside the Kafka integration test](docs/diagrams/18-ack-proxy.md) - interactive proxy walkthrough
19. [Consumer offsets and restart behavior](docs/diagrams/19-consumer-offsets.md)
20. [From booking to Dispatch offset commit](docs/diagrams/20-dispatch-commit.svg)
21. [Dispatch SQL and the automatic commit timer](docs/diagrams/21-dispatch-timer.svg)
22. [Consumer memory for one and three partitions](docs/diagrams/22-consumer-memory.svg)
23. [Aspire Phase 1 – Booking and Dispatch databases on one SQL Server](docs/diagrams/23-aspire-topology.md) · [Detailed SVG](docs/diagrams/23-aspire-topology.svg)

## Intended architecture

Solid lines show the implemented booking and publishing paths. Dashed lines show planned communication and services. Each transaction boundary below belongs to one service's own SQL Server database; there is no transaction spanning SQL Server and Kafka.

```mermaid
flowchart TD
    UI["React frontend - planned"] -.-> API["Booking API"]
    API --> SAVE["One SaveChangesAsync call"]

    subgraph BOOKDB["Booking database - one atomic transaction (implemented)"]
        BOOK[(Bookings)]
        OUTBOX[(OutboxMessages)]
    end
    SAVE --> BOOK
    SAVE --> OUTBOX
    OUTBOX --> PUB["Outbox publisher - SQL session lock"]
    PUB --> K["Apache Kafka - one broker"]

    K --> DC["Dispatch consumer group"]
    K -.-> NC["Notification consumer group - planned"]
    K -.-> BC["Billing consumer group - planned"]

    subgraph DISPATCHDB["Dispatch database - one atomic transaction"]
        DI[(Inbox)]
        DD[(Dispatch projection)]
    end
    DC --> DI
    DC --> DD

    subgraph NOTIFYDB["Notification database - one atomic transaction (planned)"]
        NI[(Inbox)]
        ND[(Notifications)]
    end
    NC -.-> NI
    NC -.-> ND

    subgraph BILLDB["Billing database - one atomic transaction (planned)"]
        BI[(Inbox)]
        BD[(Invoices)]
    end
    BC -.-> BI
    BC -.-> BD

    DD -.-> READ["Dispatch read API - planned"]
    READ -. "Polling initially" .-> UI
    READ -.-> HUB["SignalR - later"]
    HUB -. "Live updates" .-> UI
    ND -.-> NAPI["Notification read API - planned"]
    BD -.-> BAPI["Billing read API - planned"]
    NAPI -.-> UI
    BAPI -.-> UI
    K -.-> ANALYTICS["Stream processor - later"]
    ANALYTICS -.-> AT["Analytics output topic - later"]
```

The outbox protects the producer's intent to publish: either the booking and event both commit, or neither does. The publisher reads pending rows, sends their stored payloads, and marks them published only after Kafka acknowledges delivery.

The transactional inbox protects each consumer from duplicate effects. A consumer will save its inbox record and business change in one local transaction, then commit the Kafka offset. If Kafka redelivers an already-processed event after a crash, its stable event ID allows the consumer to skip the duplicate. Dispatch implements this pattern. Billing and Notifications are planned.

Each consumer service owns a separate database and consumer group. Instances within a group share work through partition assignment and share that service's database. Independent groups each receive the event stream. The frontend will use authenticated APIs, never direct database or Kafka access.

## Current API

| Method | Route | Behavior |
|---|---|---|
| GET | `/health` | API liveness |
| GET | `/health/database` | Database connectivity status and database name |
| GET | `/api/tenants` | List seeded tenants and their IDs |
| POST | `/api/tenants/{tenantId}/customers` | Create customer; return 201 and Location |
| GET | `/api/tenants/{tenantId}/customers` | List tenant customers (not yet paginated) |
| GET | `/api/tenants/{tenantId}/customers/{id}` | Get customer or 404 |
| POST | `/api/tenants/{tenantId}/bookings` | Save booking and pending event; return 201 and Location |
| GET | `/api/tenants/{tenantId}/bookings?page=1&pageSize=20` | List tenant bookings; page size 1–100 |
| GET | `/api/tenants/{tenantId}/bookings/{id}` | Get booking or 404 |

The customer used for a booking must belong to the selected tenant. Booking requests use UTC timestamps ending in `Z`; fares must fit decimal(18,2), with at most two decimal places. New bookings start in `Created` status.

The database health endpoint currently returns HTTP 200 even when its JSON status is `Unhealthy`; it is not yet a complete readiness probe. The liveness endpoint does not check SQL Server or Kafka. OpenAPI is available at `/openapi/v1.json` in Development.

## Outbox and event contract

See [Reading a VehicleFlow booking event](docs/booking-event-fields.md) for examples of versions, tracing IDs and retries.

`OutboxMessages` stores a sequence, stable event ID, tenant/booking IDs, aggregate version, event type and schema version, topic, key, JSON payload, occurrence time, and nullable publication time. A null `PublishedAtUtc` means pending. Unique constraints protect event identity and the booking's event version.

Booking and Dispatch reference [VehicleFlow.Contracts](VehicleFlow.Contracts/Events/Bookings) for the JSON envelope, booking event data and event type names. Each API owns its database entities and request models.

The serialized `BookingEventEnvelope<BookingCreatedData>` contains:

- Event identity and type for duplicate detection and event routing.
- Schema version for the message format; aggregate version for the booking's business change sequence. SQL `RowVersion` is a separate concurrency token.
- Tenant and booking IDs, occurrence time, correlation ID, and causation ID.
- Customer, pickup/drop-off, planned UTC interval, fare, currency, and notification recipient IDs.

Creation starts aggregate version 1. Future transitions must increment it. Correlation and causation currently both use the HTTP request identifier. Notification recipients are empty until validated user accounts exist.

The booking topic is `vehicleflow.booking-events.v1`, keyed by `{tenantId}:{bookingId}`. The worker is enabled in Development. Retries reuse the stored event ID and payload. An outbox does not prevent repeated HTTP requests from creating separate bookings; command idempotency is still pending.

### Publisher coordination

Phase 1 is implemented. Phase 2 is planned. Use one strategy per run.

| Phase | Strategy | Behavior and trade-off |
|---|---|---|
| 1 | SQL Server `sp_getapplock` | One worker holds an exclusive session lock and publishes pending rows sequentially. Another worker can take over when the session ends. A failed message delays all bookings. |
| 2 | Lease-based claiming | Workers atomically claim the earliest pending event for different bookings in parallel. Expired claims can be recovered. A claim token prevents a stale worker from marking a reclaimed row published. Later versions of the same booking wait. |

Both modes will mark `PublishedAtUtc` only after Kafka acknowledges the send. On shutdown, workers will stop taking work, wait a bounded time for active sends and leave uncertain deliveries pending. Retries reuse the original event ID so consumer inboxes can recognize duplicates.

**Phase 3** will compare throughput, oldest pending event age, recovery time and duplicate deliveries under the same workload. Tests will cover competing workers, lock loss, lease expiry, shutdown during publishing and crashes after acknowledgement. Both modes must preserve per-booking order and prevent duplicate business effects.

## Run locally

Prerequisites: .NET 11 SDK, Docker Desktop running Linux containers, and optionally Visual Studio with .NET 11 support and SQL Server Management Studio.

### 1. Start SQL Server and Kafka

Create an untracked `.env` file beside `compose.yaml` with your own strong local password:

```dotenv
SQL_SERVER_PASSWORD=replace-with-your-own-strong-password
```

From the repository root:

```powershell
docker compose config --quiet
docker compose up -d sqlserver kafka kafka-init
docker compose logs kafka-init
docker compose logs -f sqlserver
```

Wait for SQL Server to report it is ready for client connections. Ctrl+C stops following logs, not the container. Compose binds `127.0.0.1:14330` to the container's port 1433 and persists data in the `sqlserver-data` named volume.

SSMS connects to `127.0.0.1,14330` with SQL Server authentication, user `sa`, and your local password. For this local container, enable trust for its server certificate. Changing `.env` alone does not change the password of an already-initialized SQL Server instance.

### 2. Configure the API connection

In Visual Studio, right-click the Booking API project and choose **Manage User Secrets**. Set:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=127.0.0.1,14330;Database=VehicleFlow.Booking;User Id=sa;Password=<your-local-password>;Encrypt=True;TrustServerCertificate=True;"
  }
}
```

Use the same SQL login password configured for the container. Compose reads `.env`; ASP.NET Core does not automatically read it. In Development, the API reads User Secrets. Neither file should be committed. The trust-server-certificate setting here is for local development.

### 3. Apply migrations

```powershell
dotnet restore VehicleFlow.slnx
dotnet build VehicleFlow.slnx
```

In Visual Studio's **Package Manager Console**, select `VehicleFlow.Booking.Api` as the Default project and startup project, then run:

```powershell
Update-Database
```

This applies the checked-in customer, tenant, booking, and outbox migrations and seeds two tenants. Do not generate duplicate migrations just to set up an existing checkout. No startup migration runner is implemented.

### 4. Run and exercise the API

```powershell
dotnet run --project VehicleFlow.Booking.Api --launch-profile https
```

The launch profile uses HTTPS port 7051 and HTTP port 5085. Trust the development certificate if needed:

```powershell
dotnet dev-certs https --trust
```

Use `VehicleFlow.Booking.Api.http` to list tenants, select a tenant ID, create a customer, and use that customer's ID to create a booking. Replace placeholder IDs in the file. Follow the returned Location URL and try the list endpoints. Reading a record under a different tenant should return 404, but tenant authorization is not implemented yet.

Inspect `OutboxMessages` in SSMS. A pending row has a null `PublishedAtUtc`. The worker may have already set this timestamp by the time you look. Match the event ID with the JSON in KafkIO on `127.0.0.1:9092`.

## Kafka producer integration tests

With Docker running in Linux container mode and the .NET 11 SDK installed, run this from the repository root.

```powershell
dotnet test VehicleFlow.Kafka.IntegrationTests --logger "console;verbosity=detailed"
```

In Visual Studio, open **Test Explorer** and run [ProducerIdempotenceTests](VehicleFlow.Kafka.IntegrationTests/ProducerIdempotenceTests.cs). The first run may pull `apache/kafka:4.1.2`. The fixture starts a disposable broker on a random loopback port and removes it after the tests. Each case gets a unique single-partition topic. No Compose services, API host, SQL database or secrets are required.

| Scenario | Application calls | Produce requests | Records read back |
|---|---:|---:|---:|
| Drop first ACK, idempotence off | 1 | 2 | 2 |
| Drop first ACK, idempotence on | 1 | 2 | 1 |
| Two explicit sends, idempotence on | 2 | 2 | 2 |

The [test proxy](VehicleFlow.Kafka.IntegrationTests/AckProxy.cs) closes the connection after receiving the first Produce response and before forwarding it. Disconnect logs during those cases are expected. The tests use the Booking API's KafkaProducer with test-specific options and check the offsets, keys and payloads in Kafka. The third test simulates an application resend. It does not exercise SQL recovery or a real worker crash. See [diagram 17](docs/diagrams/17-idempotence.md).

## Verification status

Build checks have passed. An isolated SQL Server integration check applied the migrations, verified that booking creation saved both the booking and pending event, checked event metadata/payload, and forced an invalid outbox payload to confirm that neither new record persisted after failure. The temporary verification database was removed.

Manual checks confirmed delivery of a BookingCreated event and recovery after a broker outage. The API saved a booking while Kafka was down. The worker reached attempt two and published after Kafka restarted without restarting the API. See the [recovery sequence](docs/diagrams/11-recovery.md). Automated recovery tests, CI and browser tests remain planned. Database application and endpoint results depend on the local migrations and configuration being current.

## Planned capabilities and roadmap

1. Finish the Booking service foundation: authentication, trusted tenant membership, role-based access, and command idempotency.
2. Add driver/vehicle management, assignment, start/complete/cancel transitions, and database-backed scheduling conflict protection.
3. Compare the current single-publisher session lock with parallel leases and test recovery.
4. Extend Dispatch beyond BookingCreated and implement Notifications, and Billing with separate databases, inbox deduplication, and independent consumer groups.
5. Build the React frontend with API polling, pending/error states, and tenant identity derived from login.
6. Verify duplicates, outages, rebalances, consumer scaling, dead letters, and controlled service-specific replay.
7. Expand automated tests, CI, diagnostics, and operations documentation.
8. Extend the dashboard with SignalR and evaluate windowed stream analytics.
9. Add a separate multi-broker KRaft configuration with replication and failover experiments.

Reliability goals include offset commits only after durable processing, per-booking event order, optimistic concurrency, safe reservations, bounded retries, durable recovery records, and observable eventual consistency. The design uses at-least-once delivery and duplicate-resistant effects, not a blanket end-to-end exactly-once guarantee. Topic partitions alone do not preserve order if a future publisher sends a booking's events out of order.

The initial Kafka setup uses one broker. A later cluster will use separate containers, node identities, listeners, and volumes. Multiple nodes on one laptop enable node-failure experiments but do not protect against laptop failure.

Invoices will be application records, not card charges. External SMS/email, real payment processing, and live GPS tracking are outside the initial implementation. No frontend or consumer startup instructions exist yet because those services are not implemented.

### Optional Kafka learning milestones

Start after the Booking publisher and Dispatch consumer work end to end. Keep these services optional for local development.

- [ ] **Schema Registry** — Register a JSON Schema for `BookingCreated` in a test subject. Check that a compatible change passes and an incompatible fare type change fails under backward compatibility rules.
- [ ] **Kafka Connect** — Run a Connect worker, connect KafkIO to its REST API and inspect connector and task status.
- [ ] **Debezium and SQL Server CDC** — Capture new outbox inserts in an isolated test setup. Compare delivery, ordering and restart behavior with the .NET polling publisher. Run only one publisher per test stream and verify that retries preserve event IDs.
- [ ] **ksqlDB** — Count `BookingCreated` events per tenant in five-minute windows using event time. Replay a duplicate to see how raw event counts differ from unique bookings, then evaluate the results for the live dashboard.

## Configuration and credentials

Keep `.env`, User Secrets, local overrides, and credentials out of Git. Build output, Visual Studio state, and frontend dependencies are excluded by `.gitignore`. Use synthetic data. The local `sa` account is a development convenience; independently deployed services should have their own database credentials and permissions.

## License

See [LICENSE](LICENSE) for the Apache License 2.0 terms.
