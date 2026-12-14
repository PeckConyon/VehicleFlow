# 10. Consumer groups and the live dashboard

Trace planned downstream work through Dispatch to the browser.

```mermaid
flowchart LR
    K["Booking events"] --> A["Partition 0"]
    K --> B["Partition 1"]
    K --> C["Partition 2"]
    subgraph Dispatch["Dispatch group"]
      D1["Instance 1"]
      D2["Instance 2"]
    end
    A --> D1
    B --> D1
    C --> D2
    K --> N["Notifications group reads all partitions"]
    K --> I["Billing group reads all partitions"]
    D1 --> S[("Dispatch inbox and projection")]
    D2 --> S
    S --> R["Read API"]
    U["React dashboard"] -->|Poll| R
    R -->|Latest state| U
    R -.->|Later| H["SignalR"]
    H -.->|Push updates| U
```

**Reading note** — The assignment is illustrative. Each partition has one active owner within a group. A second group reads independently. For live tracking, a future location consumer could push coordinates through SignalR. Windowed analytics can run separately from the UI.

[All diagrams](../../README.md#diagram-guide) · [Previous](09-cluster.md) · [Next](11-recovery.md)
