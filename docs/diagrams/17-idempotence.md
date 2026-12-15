# 17. Producer idempotence and a lost acknowledgement

The worker calls `ProduceAsync` **once**. Kafka stores event E1, but the acknowledgement (ACK) is lost. The client retries internally. Both examples start with an empty partition and assume the retry succeeds.

```mermaid
flowchart TD
    W["Outbox worker reads E1 from SQL"] --> P["KafkaProducer calls ProduceAsync once"]
    P --> C{"EnableIdempotence at producer creation"}
    C -->|false| A["librdkafka sends E1"]
    C -->|true in VehicleFlow| B["librdkafka sends E1 with producer ID 42, epoch 0, sequence 0"]
    A --> D["Broker appends E1 at offset 0"]
    B --> E["Broker appends E1 at offset 0 and tracks the sequence"]
    D --> F["ACK lost before reaching producer"]
    E --> G["ACK lost before reaching producer"]
    F --> H["Client retries E1 internally"]
    G --> I["Client retries with same ID, epoch and sequence"]
    H --> J["Broker appends E1 again at offset 1"]
    I --> K["Broker recognizes retry and skips append"]
    J --> L["Two records in partition 1"]
    K --> M["One record in partition 1"]
    L --> N["ACK arrives and ProduceAsync completes"]
    M --> N
    N --> O["Publisher saves PublishedAtUtc in SQL"]
    style L fill:#fde2df,color:#751b13,stroke:#ad3528
    style M fill:#def7e5,color:#135529,stroke:#27854a
```

## What changes on a second application call?

```mermaid
sequenceDiagram
    participant S as SQL outbox
    participant W as Publisher
    participant P as Producer
    participant K as Kafka
    S->>W: Pending event E1
    W->>P: First ProduceAsync call
    P->>K: Append E1
    K-->>W: Delivery confirmed through producer
    Note over W: Crash before saving PublishedAtUtc
    S->>W: Restart finds E1 pending
    W->>P: New ProduceAsync call for E1
    P->>K: Append E1 as a new send
    Note over K: Two offsets can now contain E1
```

| Identifier | Purpose |
|---|---|
| Booking key | Routes related events to a partition |
| Producer ID, epoch and per-partition sequence | Let Kafka recognize internal retries of a batch |
| Offset | Identifies a position in a partition |
| EventId | Lets the planned consumer inbox recognize a repeated business event |

The producer gets its ID from Kafka. These numbers are illustrative. In this example the SQL attempt count is one on both branches of the first chart. A broker that was down before receiving the first send would have no stored copy to duplicate.

See [Kafka delivery semantics](https://kafka.apache.org/41/design/design/#semantics) and [the planned inbox](08-duplicates.md).

[All diagrams](../../README.md#diagram-guide) · [Previous](16-versions.md)

[Next: Inside the Kafka integration test](18-ack-proxy.md)
