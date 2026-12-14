# 3. Request state and memory

Trace each order reference from the thread pool to the managed heap.

```mermaid
flowchart LR
    T1["Thread 1 stack"] -->|Starts A| A["Async state A"]
    T2["Thread 2 stack"] -->|Starts B| B["Async state B"]
    subgraph Heap["Managed heap while suspended"]
      HA["HttpContext A"] --> SA["Request scope A and DbContext A"]
      HB["HttpContext B"] --> SB["Request scope B and DbContext B"]
      A --> OA["Booking A"]
      B --> OB["Booking B"]
    end
    T2 -.->|May resume A| A
    T1 -.->|May resume B| B
```

**Reading note** — The arrows illustrate different moments. Each invocation retains the booking reference it needs. HttpContext carries HTTP information. A shared static field could still mix data across requests.

[All diagrams](../../README.md#diagram-guide) · [Previous](02-requests.md) · [Next](04-booking.md)
