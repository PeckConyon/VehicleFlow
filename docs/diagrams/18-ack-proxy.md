# 18. Inside the Kafka integration test

[Open the interactive walkthrough](18-ack-proxy.html) in a browser from your local checkout. Choose a scenario and use Next or Play. The animation illustrates the measured test results, with example ports.

```mermaid
flowchart TD
    X["xUnit"] --> F["KafkaFixture starts a temporary broker and AckProxy"]
    F --> T["Test creates a fresh topic and resets counters"]
    T --> P["KafkaProducer connects to proxy Port"]
    P --> L["TCP listener accepts the connection"]
    L --> A["acceptLoop adds a RelayAsync task to connections"]
    A --> R["ReadFrameAsync reads the size and request bytes"]
    R --> K["Forward request to Kafka"]
    K --> B["Read complete reply and count Produce request"]
    B --> D{"Is dropNext armed?"}
    D -->|Yes| E["Clear flag, increment Dropped and close this connection"]
    E -->|Internal retry| L
    D -->|No| H["Forward reply to producer"]
    H --> V["Test checks counters, offsets, keys and payloads"]
    V -->|After all cases| S["Cancel shutdown token, await acceptLoop and all relays, remove broker"]
```

The listener stays open when a single connection closes. Each relay handles one connection, which can carry many requests. The proxy only drops a Produce reply. The client can reconnect and retry while the original application call is still awaiting its result.

[Proxy source](../../VehicleFlow.Kafka.IntegrationTests/AckProxy.cs) · [Tests](../../VehicleFlow.Kafka.IntegrationTests/ProducerIdempotenceTests.cs) · [Previous](17-idempotence.md) · [Guide](../../README.md#diagram-guide)
