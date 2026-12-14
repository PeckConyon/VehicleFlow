# 15. Controlled partition expansion

```mermaid
flowchart TD
    A["Pause every publisher for this topic"] --> B["Finish active sends and SQL updates"]
    B --> C["Drain each ordering-sensitive consumer group"]
    C --> D{"Processing complete and offsets committed?"}
    D -->|No| C
    D -->|Yes| E["Increase partitions"]
    E --> F["Refresh producer metadata and verify assignments"]
    F --> G["Resume all publishers"]
```

**Reading note** — The API can keep writing to its SQL outbox during the pause. This proposed procedure protects the live cutover. A replay from the beginning can still encounter versions out of order.

[All diagrams](../../README.md#diagram-guide) · [Previous](14-expansion.md) · [Next](16-versions.md)
