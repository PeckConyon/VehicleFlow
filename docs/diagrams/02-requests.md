# 2. Concurrent requests

See how two bookings stay separate when threads switch.

```mermaid
sequenceDiagram
    participant K as Kestrel
    participant A as Request A
    participant B as Request B
    participant S as SQL Server
    K->>A: Thread 1 starts booking A
    A->>S: Await save A
    K->>B: Thread 1 is available for booking B
    B->>S: Await save B
    S-->>B: B completes first
    B-->>K: Response B
    S-->>A: A completes later
    A-->>K: Thread 2 resumes A and returns response A
```

**Reading note** — This is one possible schedule. Each request has its own HttpContext and dependency injection scope. The async method preserves its own locals across an incomplete await, even when a different thread resumes it.

[All diagrams](../../README.md#diagram-guide) · [Previous](01-startup.md) · [Next](03-memory.md)
