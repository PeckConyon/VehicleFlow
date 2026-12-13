# Reading a VehicleFlow booking event

Imagine a customer books a trip from Auckland Airport to Auckland CBD for NZD 85.50. The API saves a booking and a pending outbox row together. Open the row’s `Payload` to see the complete event. The examples use short labels in place of GUIDs and request identifiers.

## Why do both IDs contain the request ID?

In [BookingsController.Create](../VehicleFlow.Booking.Api/Controllers/BookingsController.cs), the HTTP request starts the workflow **and** directly causes the first event. Both answers are R100.

```csharp
var requestId = HttpContext.TraceIdentifier;
// Arguments in the envelope constructor
CorrelationId: requestId,
CausationId: requestId,
```

**CorrelationId** answers “Which workflow am I following?” Search for R100 to find related work across services. **CausationId** answers “Which request or event directly caused this one?” Follow it one step back.

Suppose a future automatic assignment service reacts to creation and a notification service reacts to assignment. Only the creation row is implemented today.

| What happened | EventId | CorrelationId | CausationId | Immediate cause |
|---|---|---|---|---|
| BookingCreated | E001 | R100 | R100 | The HTTP request |
| DriverAssigned | E002 | R100 | E001 | BookingCreated |
| NotificationCreated | E003 | R100 | E002 | DriverAssigned |

A downstream producer would pass these arguments when reacting to an incoming event.

```csharp
CorrelationId: incomingEvent.CorrelationId,
CausationId: incomingEvent.EventId,
```

If a dispatcher manually assigns the driver in a separate HTTP request R200, that request can start a new workflow. Both IDs would then be R200 under the current convention. The **BookingId** stays B001. Use it to find the whole trip across workflows. NotificationCreated is illustrative and would belong to the notification service.

## Why two versions?

**SchemaVersion** tells readers how to interpret the JSON for a particular event type. For example, the current BookingCreated fare fields look like this.

```json
{ "agreedFare": 85.50, "currency": "NZD" }
```

A hypothetical schema 2 might group them together.

```json
{ "fare": { "amount": 85.50, "currency": "NZD" } }
```

Consumers replaying old messages could select the matching reader using EventType and SchemaVersion. A new booking created with schema 2 would still start at aggregate version 1.

**AggregateVersion** counts business changes to one booking. Here is a planned trip lifecycle with unchanged message formats.

| BookingId | Change | AggregateVersion | SchemaVersion |
|---|---|---:|---:|
| B001 | BookingCreated | 1 | 1 |
| B001 | DriverAssigned | 2 | 1 |
| B001 | TripStarted | 3 | 1 |
| B001 | TripCompleted | 4 | 1 |

Dispatch at version 3 should ignore a late version 2. Dispatch at version 2 receiving version 4 should preserve the event for recovery and check for missing version 3. This assumes Dispatch tracks every booking change. The API currently creates version 1. Future transitions must increment it.

## What changes on a retry?

If Kafka acknowledges E001 and the publisher crashes before updating `PublishedAtUtc`, the same outbox row may be sent again. Reuse its stored payload. The event ID, both tracing IDs and both versions stay unchanged. The planned consumer inbox uses the event ID to recognize duplicate delivery.

| Other field | Purpose |
|---|---|
| TenantId and BookingId | Identify the organization and trip. Together they form the Kafka message key. |
| OccurredAtUtc | Time of the business change. Publication may happen later. |
| Data | Snapshot of customer ID, addresses, schedule, fare and recipient IDs. Recipients are empty until accounts exist. |
| Sequence | SQL identity used to scan the outbox across bookings. |
| RowVersion | SQL Server concurrency token for detecting conflicting writes to the booking. |

See the [event contract](../VehicleFlow.Booking.Api/Events/BookingCreatedData.cs) and [outbox entity](../VehicleFlow.Booking.Api/Entities/OutboxMessage.cs).
