# 8. Redelivery and the transactional inbox

See why a successful Kafka send can still produce a duplicate.

```mermaid
sequenceDiagram
    participant P as Publisher
    participant K as Kafka
    participant D as Dispatch (planned)
    participant S as Dispatch SQL (planned)
    P->>K: Send event E1
    K-->>P: Acknowledged
    Note over P: Crash before SQL marks E1 published
    P->>K: Restart and resend E1
    K->>D: First delivery
    D->>S: Commit inbox E1 and projection together
    D->>K: Commit offset
    K->>D: Duplicate E1
    D->>S: Detect existing inbox ID
    D->>K: Commit offset without repeating the change
```

**Reading note** — A booking key repeats across events. EventId identifies one event and survives retries. Each planned consumer needs its own durable uniqueness check. Producer idempotence alone cannot close the gap between Kafka and SQL.

[All diagrams](../../README.md#diagram-guide) · [Previous](07-shutdown.md) · [Next](09-cluster.md)
