using Confluent.Kafka;

namespace VehicleFlow.Booking.Api.Options;

public sealed class KafkaOptions
{
    public const string SectionName = "Kafka";

    public string BootstrapServers { get; set; } = "";
    public string ClientId { get; set; } = "";
    public SecurityProtocol SecurityProtocol { get; set; }
    public Acks Acks { get; set; } = Acks.All;
    public bool EnableIdempotence { get; set; } = true;
}
