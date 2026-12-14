# 6. Lock and retry cycle

Learn how workers coordinate and why the oldest pending event can delay later ones.

```mermaid
flowchart TD
    A["Open dedicated SQL session"] --> B{"Exclusive application lock acquired?"}
    B -->|Busy| F["Close session and dispose scope"]
    B -->|Yes| C["Read lowest unpublished Sequence"]
    C --> D{"Row exists and retry is due?"}
    D -->|No| F
    D -->|Yes| E["Increment AttemptCount and save LastAttemptAtUtc"]
    E --> G["Check shutdown then attempt publish"]
    G -->|Delivery failure| H["Save LastError and NextAttemptAtUtc"]
    H --> F
    F --> I["Wait 30 seconds in Development"]
    I --> A
    G -->|Acknowledged| J["Save PublishedAtUtc and clear retry fields"]
    J --> K["Close session and dispose scope"]
    K -->|Immediately| A
```

**Reading note** — The session owns the named lock VehicleFlow.Booking.OutboxPublisher. Other cooperating workers skip a busy lock immediately. The Booking API can still insert rows. Retry delays are 2, 4, 8, 16, 32 and then 60 seconds. This delay gives no worker ownership of the row. Closing the session releases the lock, including on exceptions.

[All diagrams](../../README.md#diagram-guide) · [Previous](05-scope.md) · [Next](07-shutdown.md)
