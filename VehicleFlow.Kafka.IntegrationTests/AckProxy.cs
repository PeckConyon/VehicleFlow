using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;

namespace VehicleFlow.Kafka.IntegrationTests;

// Test-only proxy for the local plaintext broker. Each test sends one record at a time.
public sealed class AckProxy : IAsyncDisposable
{
    // Listen for TCP connections only from this computer (IPAddress.Loopback = 127.0.0.1).
    // Port 0 lets the OS choose a free port when listener.Start() runs, avoiding conflicts between tests.
    private readonly TcpListener listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource shutdown = new();
    private readonly List<Task> connections = [];
    private Task acceptLoop = Task.CompletedTask;
    private int dropNext, dropped, requests;

    public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;
    public int Requests => Volatile.Read(ref requests);
    public int Dropped => Volatile.Read(ref dropped);

    public AckProxy() => listener.Start();

    public void Start(int brokerPort) => acceptLoop = AcceptAsync(brokerPort, shutdown.Token);

    public void Reset(bool dropAck)
    {
        Interlocked.Exchange(ref requests, 0);
        Interlocked.Exchange(ref dropped, 0);
        Interlocked.Exchange(ref dropNext, dropAck ? 1 : 0);
    }

    private async Task AcceptAsync(int brokerPort, CancellationToken token)
    {
        try
        {
            while (true)
            {
                var client = await listener.AcceptTcpClientAsync(token);
                connections.Add(RelayAsync(client, brokerPort, token));
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    private async Task RelayAsync(TcpClient client, int brokerPort, CancellationToken token)
    {
        using var incoming = client;
        using var broker = new TcpClient();
        try
        {
            await broker.ConnectAsync(IPAddress.Loopback, brokerPort, token);
            var source = client.GetStream();
            var destination = broker.GetStream();
            while (true)
            {
                var request = await ReadFrameAsync(source, token);
                await destination.WriteAsync(request, token);
                var reply = await ReadFrameAsync(destination, token);

                // Kafka API key 0 is Produce. Never disrupt metadata or producer-ID requests.
                if (BinaryPrimitives.ReadInt16BigEndian(request.AsSpan(4)) == 0)
                {
                    Interlocked.Increment(ref requests);
                    if (Interlocked.Exchange(ref dropNext, 0) == 1)
                    {
                        // Kafka has replied. Close this connection before the client sees the ACK.
                        Interlocked.Increment(ref dropped);
                        return;
                    }
                }
                await source.WriteAsync(reply, token);
            }
        }
        catch (EndOfStreamException) { }
        catch (IOException ex) when (ex.InnerException is SocketException) { }
        catch (SocketException) { }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    private static async Task<byte[]> ReadFrameAsync(NetworkStream stream, CancellationToken token)
    {
        var prefix = new byte[4];
        await stream.ReadExactlyAsync(prefix, token);
        var length = BinaryPrimitives.ReadInt32BigEndian(prefix);
        if (length is < 4 or > 16_777_216)
            throw new InvalidDataException($"Unexpected Kafka frame length {length}.");

        var frame = new byte[length + 4];
        prefix.CopyTo(frame, 0);
        await stream.ReadExactlyAsync(frame.AsMemory(4), token);
        return frame;
    }

    public async ValueTask DisposeAsync()
    {
        if (shutdown.IsCancellationRequested) return;
        await shutdown.CancelAsync();
        await acceptLoop;
        listener.Stop();
        await Task.WhenAll(connections);
    }
}
