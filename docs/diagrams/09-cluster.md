# 9. Partitions and broker failover

Compare the local broker with a future three-node KRaft experiment.

```mermaid
flowchart TB
    subgraph Now["Current local cluster"]
      A["One broker and controller<br/>P0, P1, P2 each have one copy"]
    end
    subgraph Future["Planned cluster with replication factor three"]
      B["Node 1 leads P0<br/>Follows P1 and P2"]
      C["Node 2 leads P1<br/>Follows P0 and P2"]
      D["Node 3 leads P2<br/>Follows P0 and P1"]
      B <-->|Replication| C
      C <-->|Replication| D
      D <-->|Replication| B
    end
    A -.->|Separate experiment| B
```

**Reading note** — Compose starts the broker, checks that it can list topics, then runs kafka-init to create vehicleflow.booking-events.v1 if missing. Three partitions allow parallelism. Losing the only broker stops delivery. For the future experiment use three controller voters, separate volumes, minimum in-sync replicas of two and all acknowledgements. Three containers on one laptop still share a host.

[All diagrams](../../README.md#diagram-guide) · [Previous](08-duplicates.md) · [Next](10-dashboard.md)
