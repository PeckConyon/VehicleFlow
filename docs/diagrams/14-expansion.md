# 14. Changing the partition count

```mermaid
flowchart TD
    K["Same booking key with hash 839479321"] --> A["Before expansion: modulo 3 = 1"]
    K --> B["After expansion: modulo 7 = 2"]
    A --> C["Partition 1: BookingCreated, version 1"]
    B --> D["Partition 2: BookingAssigned, version 2"]
    C --> E["Consumer A"]
    D --> F["Consumer B"]
    E --> G["Dispatch may see version 2 first"]
    F --> G
```

**Reading note** — This is a future experiment. Kafka leaves historical events in place. A different partition can be processed sooner, even when the producer sent events in order.

[All diagrams](../../README.md#diagram-guide) · [Previous](13-scaling.md) · [Next](15-cutover.md)
