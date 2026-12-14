# 1. API startup

Follow Program.cs from service registration to the first HTTP request.

```mermaid
flowchart TD
    A["CreateBuilder reads configuration"] --> B["Register controllers, OpenAPI, EF Core and services"]
    B --> C["Bind Kafka and outbox options<br/>Register singleton producer and scoped publisher"]
    C --> D{"Outbox enabled?"}
    D -->|Yes| E["Register hosted worker"]
    E --> F["Build the application"]
    D -->|No| F
    F --> G["Map development OpenAPI, HTTPS redirection,<br/>authorization and controller endpoints"]
    G --> H["Run the host"]
    H --> I["Kestrel accepts requests"]
    H -->|If registered| J["Worker starts polling"]
```

**Reading note** — Registration tells .NET how to construct services. The first resolution creates the singleton producer. The worker runs independently of HTTP traffic.

[All diagrams](../../README.md#diagram-guide) · [Next](02-requests.md)
