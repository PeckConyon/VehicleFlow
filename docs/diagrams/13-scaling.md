# 13. Scaling a consumer group

```mermaid
flowchart LR
    subgraph T["Three partitions"]
      P0["Partition 0"]
      P1["Partition 1"]
      P2["Partition 2"]
    end
    subgraph D["Planned Dispatch group"]
      A["Dispatch 1"]
      B["Dispatch 2"]
      C["Dispatch 3"]
    end
    P0 --> A
    P1 --> B
    P2 --> C
```

**Reading note** — One instance could read all three partitions. Two typically split them two and one. With three, each can own one. A fourth member would have no partition to read from this topic. The group ID coordinates assignment. Start additional instances to add consumers.

[All diagrams](../../README.md#diagram-guide) · [Previous](12-routing.md) · [Next](14-expansion.md)
