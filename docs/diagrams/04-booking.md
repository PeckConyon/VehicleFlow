# 4. Booking and outbox

Follow a booking from the controller to the SQL commit and Kafka.

```mermaid
sequenceDiagram
    participant C as Client
    participant A as BookingsController
    participant B as BookingService
    participant S as SQL Server
    participant P as OutboxPublisher
    participant K as Kafka
    C->>A: Create booking
    A->>B: Validate and create
    B->>S: Save booking and BookingCreated in one transaction
    alt Commit succeeds
        S-->>B: Both rows saved
        B-->>A: Booking details
        A-->>C: HTTP 201
    else Save fails
        S-->>B: Neither row committed
    end
    opt Independently, after a successful commit
        P->>S: Read pending event
        P->>K: Publish stored JSON through KafkaProducer
        K-->>P: Acknowledge
        P->>S: Save PublishedAtUtc
    end
```

**Reading note** — The worker can read the committed row even before the HTTP response reaches the client. A Kafka outage leaves pending work in SQL. The HTTP request does not await publication.

[All diagrams](../../README.md#diagram-guide) · [Previous](03-memory.md) · [Next](05-scope.md)
