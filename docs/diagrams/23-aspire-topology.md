# 23. How everything will connect

Planned Aspire Phase 1. Visual Studio starts AppHost. Docker Compose continues to run Kafka and a single SQL Server container.

```mermaid
flowchart TB
    VS[Visual Studio F5] --> AH[VehicleFlow.AppHost]
    AH --> DCP[Developer Control Plane]
    AH --> RS[Resource Service]

    subgraph Applications
        B[Booking API]
        D1[Dispatch Instance 1]
        D2[Dispatch Instance 2]
        D3[Dispatch Instance 3]
    end

    DCP --> B
    DCP --> D1
    DCP --> D2
    DCP --> D3
    RS --> Dashboard[Aspire Dashboard]

    subgraph DockerCompose[Existing Docker Compose]
        K[Kafka Broker]
        subgraph SQL[SQL Server container]
            BDB[(VehicleFlow.Booking)]
            DDB[(VehicleFlowDispatch)]
        end
    end

    B --> BDB
    B --> K
    K --> D1
    K --> D2
    K --> D3
    D1 --> DDB
    D2 --> DDB
    D3 --> DDB
```

Booking owns the booking and outbox tables. All three Dispatch instances share the Dispatch database and its inbox. Kafka distributes partitions across the instances in the same consumer group.

[View the detailed SVG](23-aspire-topology.svg)
