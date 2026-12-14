# 5. Worker and producer lifetimes

See what gets created on each poll and what stays alive.

```mermaid
flowchart TD
    W["Hosted worker"] --> S["CreateAsyncScope per iteration"]
    S --> P["Resolve scoped OutboxPublisher"]
    P --> D["Fresh BookingDbContext"]
    P --> O["Outbox options and logger"]
    P --> K["Singleton KafkaProducer per application instance"]
    K --> C["Confluent.Kafka client"]
    C --> L["Native librdkafka buffers and connections"]
    K -.->|Host disposal| X["Dispose producer resources"]
```

**Reading note** — Each scope ends after one check. The next publisher gets a fresh change tracker and reuses the producer. Disposal releases native resources. Garbage collection separately reclaims unreachable managed objects.

[All diagrams](../../README.md#diagram-guide) · [Previous](04-booking.md) · [Next](06-poll.md)
