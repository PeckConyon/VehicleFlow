using Confluent.Kafka;

namespace VehicleFlow.Dispatch.Api.Options;

public sealed class KafkaOptions
{
    public const string SectionName = "Kafka";

    // Initial broker addresses used to discover the cluster.
    public string BootstrapServers { get; init; } = string.Empty;

    // Identifies Dispatch in broker logs and metrics.
    public string ClientId { get; init; } = string.Empty;

    // Instances in this group share partitions and resume from the group's committed offsets.
    public string GroupId { get; init; } = string.Empty;

    // The local broker uses an unencrypted connection.
    public SecurityProtocol SecurityProtocol { get; init; }

    // The worker will subscribe to this booking event topic.
    public string Topic { get; init; } = string.Empty;

    // Only applies when the group has no valid committed offset for a partition.
    public AutoOffsetReset AutoOffsetReset { get; init; } = AutoOffsetReset.Earliest;

    // Dispatch will commit explicitly after the SQL transaction succeeds.
    public bool EnableAutoCommit { get; init; } = false;

    // Receiving a record should not automatically mark its next offset ready for commit.
    public bool EnableAutoOffsetStore { get; init; } = false;
}
