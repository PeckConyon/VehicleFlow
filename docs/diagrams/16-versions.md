# 16. Handling out-of-order events

```mermaid
flowchart TD
    A["Read event and lock booking state"] --> B{"Compare version with last applied"}
    B -->|Already applied| C["Skip duplicate effect"]
    B -->|Exactly next| D["Apply change and advance version"]
    B -->|Gap| E["Store pending event durably"]
    D --> F["Apply any consecutive buffered versions"]
    C --> G["Commit local transaction with inbox state"]
    E --> G
    F --> G
    G --> H["Commit eligible Kafka offsets"]
```

**Reading note** — This planned consumer assumes every booking version is available to the group. Track buffered and applied events separately. If version 3 arrives before 2, retain it and apply it after 2. Alert on persistent gaps. Commit offsets only through contiguous durably handled records per partition.

[All diagrams](../../README.md#diagram-guide) · [Previous](15-cutover.md) · [Next](17-idempotence.md)
