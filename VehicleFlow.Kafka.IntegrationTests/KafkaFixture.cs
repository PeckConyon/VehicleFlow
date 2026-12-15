using System.Diagnostics;
using Xunit;

namespace VehicleFlow.Kafka.IntegrationTests;

public sealed class KafkaFixture : IAsyncLifetime
{
    private readonly string name = $"vehicleflow-ack-test-{Guid.NewGuid():N}";
    private bool started;
    public AckProxy Proxy { get; } = new();
    public string Address => $"127.0.0.1:{Proxy.Port}";

    public async Task InitializeAsync()
    {
        try
        {
            // Advertise the proxy so metadata discovery cannot bypass the simulated failure.
            await DockerAsync("run", "--rm", "-d", "--name", name,
                "-p", "127.0.0.1::9092",
                "-e", "KAFKA_NODE_ID=1",
                "-e", "KAFKA_PROCESS_ROLES=broker,controller",
                "-e", "KAFKA_LISTENERS=PLAINTEXT://:9092,CONTROLLER://:9093",
                "-e", $"KAFKA_ADVERTISED_LISTENERS=PLAINTEXT://{Address}",
                "-e", "KAFKA_CONTROLLER_LISTENER_NAMES=CONTROLLER",
                "-e", "KAFKA_CONTROLLER_QUORUM_VOTERS=1@localhost:9093",
                "-e", "KAFKA_OFFSETS_TOPIC_REPLICATION_FACTOR=1",
                "apache/kafka:4.1.2");
            started = true;
            var endpoint = await DockerAsync("port", name, "9092/tcp");
            Proxy.Start(int.Parse(endpoint.Split(':')[^1]));
            using var client = new Confluent.Kafka.AdminClientBuilder(new Confluent.Kafka.AdminClientConfig
            {
                BootstrapServers = Address
            }).SetLogHandler((_, _) => { }).SetErrorHandler((_, _) => { }).Build();
            client.GetMetadata(TimeSpan.FromSeconds(60));
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }

    public async Task DisposeAsync()
    {
        try
        {
            await Proxy.DisposeAsync();
        }
        finally
        {
            if (started)
            {
                started = false;
                await DockerAsync("rm", "-f", name);
            }
        }
    }

    private static async Task<string> DockerAsync(params string[] args)
    {
        var info = new ProcessStartInfo("docker")
        {
            UseShellExecute = false, RedirectStandardOutput = true,
            RedirectStandardError = true, CreateNoWindow = true
        };
        foreach (var arg in args)
            info.ArgumentList.Add(arg);

        using var process = Process.Start(info)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"docker {args[0]} failed: {await stderr}");
        return (await stdout).Trim();
    }
}
