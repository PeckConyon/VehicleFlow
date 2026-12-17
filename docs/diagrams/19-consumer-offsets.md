# 19. Where does Dispatch restart?

One partition holds Alice at offset 0, Bob at 1 and Charlie at 2. The committed offset is the next position for this consumer group and partition.

~~~mermaid
flowchart TD
  A{"Valid committed offset?"} -->|No| B{"AutoOffsetReset"}
  B -->|Earliest| C["Start at Alice, offset 0"]
  B -->|Latest| D["Wait at offset 3"]
  A -->|Yes, offset 1| E["Consume Bob. Local read position advances to 2"]
  E -->|Both automatic settings on| F["Store offset 2 in memory"]
  F -->|Timer fires before SQL saves| G["Kafka commits 2"]
  G -->|Crash before SQL commit| H["Resume at Charlie. Bob is missing in SQL"]
  E -->|Both off, planned Dispatch| I["Kafka still remembers 1"]
  I -->|Crash before SQL commit| J["Retry Bob"]
  I --> K["Commit inbox and dispatch update together"]
  K -->|Crash before offset commit| L["Replay Bob. Inbox prevents duplicate effects"]
  K -->|Commit result| M["Kafka remembers 2. Resume at Charlie"]
~~~

EnableAutoOffsetStore controls which position is marked eligible in memory. EnableAutoCommit controls periodic background commits. The proposed Dispatch consumer explicitly commits the processed result after SQL succeeds. This supplies the offset directly. If SQL fails, retry or pause that partition before committing any later record.

[Previous](18-ack-proxy.md) · [Diagram guide](../../README.md#diagram-guide)
