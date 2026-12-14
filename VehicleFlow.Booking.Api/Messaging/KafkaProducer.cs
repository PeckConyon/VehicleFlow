using Confluent.Kafka;
using Microsoft.Extensions.Options;
using VehicleFlow.Booking.Api.Options;

namespace VehicleFlow.Booking.Api.Messaging;

public sealed class KafkaProducer : IKafkaProducer, IDisposable
{
    // IProducer<TKey, TValue> uses two strings because both fields are already text.
    // Key: "tenantId:bookingId" (e.g. "T01:B42") keeps events for a booking together.
    // Value: the JSON stored in the outbox, e.g. {"eventType":"BookingCreated","bookingId":"B42"} (simplified).
    private readonly IProducer<string, string> _producer;

    public KafkaProducer(IOptions<KafkaOptions> options)
    {
        var settings = options.Value;
        var config = new ProducerConfig
        {
            BootstrapServers = settings.BootstrapServers,
            ClientId = settings.ClientId,
            SecurityProtocol = settings.SecurityProtocol,
            Acks = settings.Acks,
            EnableIdempotence = settings.EnableIdempotence
        };

        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    public async Task PublishAsync(
        string topic,
        string messageKey,
        string payload,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var message = new Message<string, string>
        {
            Key = messageKey,
            Value = payload
        };

        var delivery = await _producer.ProduceAsync(topic, message, cancellationToken);

        if (delivery.Status != PersistenceStatus.Persisted)
            throw new InvalidOperationException($"Kafka did not confirm persistence for {topic}: {delivery.Status}.");
    }

    // At normal shutdown, .NET dependency injection disposes this singleton.
    // Disposing the Confluent client releases this producer's native resources
    // (buffers and connections) in the C library librdkafka. The library can stay
    // loaded, and the .NET garbage collector handles the managed object separately.
    public void Dispose() => _producer.Dispose();
}
