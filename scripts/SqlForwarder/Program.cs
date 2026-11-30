using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

if (args is ["--check"]) return 0;
if (args is ["--check-status", var expectedHost])
{
    // Read only local daemon status on stdin. Never log the JSON (node/peer metadata).
    try
    {
        using var status = await JsonDocument.ParseAsync(Console.OpenStandardInput());
        var root = status.RootElement;
        var self = root.GetProperty("Self");
        return root.GetProperty("BackendState").GetString() == "Running" &&
            self.GetProperty("HostName").GetString() == expectedHost && self.GetProperty("Online").GetBoolean() &&
            self.GetProperty("TailscaleIPs").EnumerateArray().Any(ip => IPAddress.TryParse(ip.GetString(), out var parsed) &&
                parsed.GetAddressBytes() is [100, >= 64 and <= 127, _, _]) ? 0 : 1;
    }
    catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or IOException)
    {
        return 1;
    }
}
if (args is not [var host, var portText, var readyFile] || !IPAddress.TryParse(host, out var address) ||
    address.AddressFamily != AddressFamily.InterNetwork || !ushort.TryParse(portText, out var port) || port == 0)
    return 2;

try
{
    var listener = new TcpListener(IPAddress.Loopback, 14330);
    listener.Start(128);
    using var slots = new SemaphoreSlim(128);
    var ready = 0;
    while (true)
    {
        await slots.WaitAsync();
        var client = await listener.AcceptTcpClientAsync();
        _ = RelayAsync(client);
    }

    async Task RelayAsync(TcpClient client)
    {
        using var downstream = client;
        using var upstream = new TcpClient();
        using var relay = new CancellationTokenSource();
        try
        {
            using var connect = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await upstream.ConnectAsync(IPAddress.Loopback, 1055, connect.Token);
            var remote = upstream.GetStream();
            await ConnectViaSocksAsync(remote, address, port, connect.Token);
            if (Interlocked.CompareExchange(ref ready, 1, 0) == 0) File.WriteAllText(readyFile, "ready\n");
            var local = client.GetStream();
            var outbound = PumpAsync(local, remote, upstream.Client, relay.Token);
            var inbound = PumpAsync(remote, local, client.Client, relay.Token);
            var first = await Task.WhenAny(outbound, inbound);
            if (first.IsFaulted || first.IsCanceled) relay.Cancel();
            else relay.CancelAfter(TimeSpan.FromSeconds(30));
            await Task.WhenAll(outbound, inbound);
        }
        catch (Exception e) when (e is IOException or SocketException or OperationCanceledException) { }
        finally { slots.Release(); }
    }
}
catch (Exception e) when (e is IOException or SocketException)
{
    Console.Error.WriteLine("SQL forwarder could not maintain its loopback listener.");
    return 1;
}

static async Task PumpAsync(NetworkStream source, NetworkStream destination, Socket socket, CancellationToken token)
{
    await source.CopyToAsync(destination, 16384, token);
    socket.Shutdown(SocketShutdown.Send);
}

static async Task ConnectViaSocksAsync(NetworkStream stream, IPAddress address, ushort port, CancellationToken token)
{
    // RFC 1928: no-auth greeting followed by IPv4 CONNECT. Consume the entire variable-length reply before TDS.
    var reply = new byte[256];
    await stream.WriteAsync(new byte[] { 5, 1, 0 }, token);
    await stream.ReadExactlyAsync(reply.AsMemory(0, 2), token);
    if (reply[0] != 5 || reply[1] != 0) throw new IOException();
    byte[] request = [5, 1, 0, 1, 0, 0, 0, 0, 0, 0];
    address.GetAddressBytes().CopyTo(request, 4);
    BinaryPrimitives.WriteUInt16BigEndian(request.AsSpan(8), port);
    await stream.WriteAsync(request, token);
    await stream.ReadExactlyAsync(reply.AsMemory(0, 4), token);
    if (reply[0] != 5 || reply[1] != 0 || reply[2] != 0) throw new IOException();
    int length;
    switch (reply[3])
    {
        case 1: length = 4; break;
        case 4: length = 16; break;
        case 3:
            await stream.ReadExactlyAsync(reply.AsMemory(0, 1), token);
            length = reply[0];
            break;
        default: throw new IOException();
    }
    await stream.ReadExactlyAsync(reply.AsMemory(0, length), token);
    await stream.ReadExactlyAsync(reply.AsMemory(0, 2), token);
}
