namespace VehicleFlow.Booking.Api.Messaging;

public interface IKafkaProducer
{
    Task PublishAsync(
        string topic,
        string messageKey,
        string payload,
        CancellationToken cancellationToken);
}
