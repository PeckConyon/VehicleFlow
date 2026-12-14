# 12. From message key to partition

```mermaid
flowchart TD
    A["UTF-8 key: tenantId:bookingId"] --> B["CRC32 = 839479321"]
    B --> C["839479321 modulo 3 = 1"]
    subgraph Topic["vehicleflow.booking-events.v1"]
      P0["Partition 0"]
      P1["Partition 1, offset 0: BookingCreated"]
      P2["Partition 2"]
    end
    C --> P1
    P1 -.-> F["Later events with the same key go to partition 1"]
```

**Reading note** — The sample key was `11111111-1111-1111-1111-111111111111:f351adcd-1217-4df5-9396-8a456e0b766f`. Compose creates three partitions. The default librdkafka partitioner hashes nonempty keys. Keep the key bytes, partitioner and partition count stable for consistent routing. Offsets count positions within one partition.

[All diagrams](../../README.md#diagram-guide) · [Previous](11-recovery.md) · [Next](13-scaling.md)
