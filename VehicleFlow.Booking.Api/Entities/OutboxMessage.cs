namespace VehicleFlow.Booking.Api.Entities;

public class OutboxMessage
{
    /// <summary>Local outbox order across bookings. Each booking has its own AggregateVersion.</summary>
    public long Sequence { get; set; }
    /// <summary>Stable across retries so a consumer can recognize a redelivery.</summary>
    public Guid EventId { get; set; }
    public Guid TenantId { get; set; }
    public Guid BookingId { get; set; }
    /// <summary>Change number within this booking. Retrying publication keeps the same number.</summary>
    public long AggregateVersion { get; set; }
    public required string EventType { get; set; }
    /// <summary>Format of the stored event JSON. Consumers use it with EventType to interpret the payload.</summary>
    public int SchemaVersion { get; set; }
    public required string Topic { get; set; }
    /// <summary>Tenant and booking IDs form the Kafka partition key for this booking.</summary>
    public required string MessageKey { get; set; }
    /// <summary>Full envelope JSON, including CorrelationId and CausationId. Reuse it on retries.</summary>
    public required string Payload { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    /// <summary>Null while pending. The publisher will set this after Kafka acknowledges delivery.</summary>
    public DateTime? PublishedAtUtc { get; set; }

    /// <summary>Number of publisher attempts, including the initial send.</summary>
    public int AttemptCount { get; set; }
    public DateTime? LastAttemptAtUtc { get; set; }

    /// <summary>Earliest retry time. Null means no delay for an unpublished event.</summary>
    public DateTime? NextAttemptAtUtc { get; set; }

    /// <summary>Sanitized failure summary. Clear after successful publication.</summary>
    public string? LastError { get; set; }
}
