# 7. Shutdown and cancellation

Follow the pre-send guard, the grace period and both possible SQL outcomes.

```mermaid
flowchart TD
    A["Attempt saved"] --> B["Create drain and register callback on stoppingToken"]
    B --> C{"Shutdown already requested at the guard?"}
    C -->|Yes| D["Throw before sending"]
    D --> P["Row stays pending"]
    C -->|No| E["Send with drain.Token and await Kafka acknowledgement"]
    E --> F["Save PublishedAtUtc with drain.Token"]
    F -->|Commit confirmed| G["Row is published"]
    E -.->|Shutdown during send| H["Callback starts one 10-second timer"]
    F -.->|Shutdown during save| H
    H --> I{"Acknowledgement and SQL save complete before expiry?"}
    I -->|Yes| G
    I -->|Still waiting| J["Request cancellation of remaining work"]
    J -->|SQL committed despite cancellation| G
    J -->|No SQL commit| P
    classDef pending fill:#fff1ce,color:#513400,stroke:#b57a00
    classDef done fill:#ddfce7,color:#144829,stroke:#168349
    class P pending
    class G done
```

**Reading note** — Register installs the callback. If shutdown already started, it runs immediately. ThrowIfCancellationRequested checks once before the send. With no shutdown there is no grace timer. The dotted arrows show timing possibilities. The last two arrows describe database outcomes, not a second query. On exit the registration is disposed first, then the token source.

[All diagrams](../../README.md#diagram-guide) · [Previous](06-poll.md) · [Next](08-duplicates.md)
