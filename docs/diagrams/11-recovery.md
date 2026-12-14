# 11. Kafka outage and recovery

```mermaid
sequenceDiagram
    participant W as Worker
    participant S as SQL outbox
    participant P as Kafka producer
    participant K as Broker
    W->>S: Record attempt 1
    W->>P: Await delivery
    loop While broker is unavailable and delivery is pending
        P--xK: Reconnect or retry
    end
    P-->>W: Delivery timeout
    W->>S: Save error and next eligible time
    Note over W,S: Release session lock and wait for next poll
    W->>S: Reacquire lock and record attempt 2
    W->>P: Send the same event ID
    Note over P,K: Broker restarts during attempt 2
    P->>K: Deliver as soon as connected
    K-->>P: Acknowledge
    P-->>W: Persisted
    W->>S: Save PublishedAtUtc and clear retry fields
    Note over W: Check next row immediately
```

**Reading note** — The producer's default five-minute delivery timeout is an upper bound. Internal retries do not increment AttemptCount. The first outbox retry becomes eligible after two seconds, but the worker waits for its next poll (30 seconds in Development). A successful send skips that delay. The ten-second shutdown grace applies only when the API is stopping.

[All diagrams](../../README.md#diagram-guide) · [Previous](10-dashboard.md) · [Next](12-routing.md)
