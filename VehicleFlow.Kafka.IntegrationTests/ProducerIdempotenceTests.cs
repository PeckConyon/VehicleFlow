using Confluent.Kafka;
using Confluent.Kafka.Admin;
using Microsoft.Extensions.Options;
using VehicleFlow.Booking.Api.Messaging;
using VehicleFlow.Booking.Api.Options;
using Xunit;
using Xunit.Abstractions;

namespace VehicleFlow.Kafka.IntegrationTests;

public sealed class ProducerIdempotenceTests(KafkaFixture broker, ITestOutputHelper output)
    : IClassFixture<KafkaFixture>
{
    [Fact]
    public Task Lost_ack_without_idempotence_stores_two_copies() =>
        VerifyAsync(idempotent: false, dropAck: true, calls: 1, expectedRecords: 2);

    [Fact]
    public Task Lost_ack_with_idempotence_stores_one_copy() =>
        VerifyAsync(idempotent: true, dropAck: true, calls: 1, expectedRecords: 1);

    [Fact]
    public Task Separate_calls_with_idempotence_still_store_two_copies() =>
        VerifyAsync(idempotent: true, dropAck: false, calls: 2, expectedRecords: 2);

    private async Task VerifyAsync(bool idempotent, bool dropAck, int calls, int expectedRecords)
    {
        const string key = "tenant-A:booking-A";
        const string payload = """{"eventId":"E1","eventType":"BookingCreated"}""";
        var topic = $"booking-{Guid.NewGuid():N}";
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        using var admin = new AdminClientBuilder(new AdminClientConfig
        {
            BootstrapServers = broker.Address
        }).Build();
        await admin.CreateTopicsAsync([new TopicSpecification
        {
            Name = topic, NumPartitions = 1, ReplicationFactor = 1
        }]).WaitAsync(timeout.Token);

        using var producer = new KafkaProducer(Options.Create(new KafkaOptions
        {
            BootstrapServers = broker.Address,
            ClientId = "idempotence-test",
            SecurityProtocol = SecurityProtocol.Plaintext,
            Acks = Acks.All,
            EnableIdempotence = idempotent
        }));

        broker.Proxy.Reset(dropAck);
        for (var i = 0; i < calls; i++)
            await producer.PublishAsync(topic, key, payload, timeout.Token);

        // Inspect the actual log. A successful delivery report alone cannot detect duplicates.
        using var reader = new ConsumerBuilder<string, string>(new ConsumerConfig
        {
            BootstrapServers = broker.Address,
            GroupId = topic,
            EnableAutoCommit = false
        }).Build();
        var partition = new TopicPartition(topic, new Partition(0));
        var offsets = reader.QueryWatermarkOffsets(partition, TimeSpan.FromSeconds(10));
        output.WriteLine($"Calls={calls}, Produce requests={broker.Proxy.Requests}, " +
                         $"dropped ACKs={broker.Proxy.Dropped}, records={offsets.High.Value}");
        Assert.Equal(dropAck ? 1 : 0, broker.Proxy.Dropped);
        Assert.Equal(2, broker.Proxy.Requests);
        Assert.Equal(0L, offsets.Low.Value);
        Assert.Equal((long)expectedRecords, offsets.High.Value);

        reader.Assign(new TopicPartitionOffset(partition, Offset.Beginning));
        for (var i = 0; i < expectedRecords; i++)
        {
            var record = reader.Consume(timeout.Token);
            Assert.Equal((long)i, record.Offset.Value);
            Assert.Equal(key, record.Message.Key);
            Assert.Equal(payload, record.Message.Value);
        }
    }
}
