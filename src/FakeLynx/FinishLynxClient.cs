using System.Net.Sockets;

namespace FakeLynx;

public enum ConnectionState
{
    Disconnected,
    Connecting,
    Connected,
    Error,
}

public class FinishLynxClient : IDisposable
{
    private TcpClient? _tcpClient;
    private readonly PacketSerializer _serializer = new();

    public ConnectionState State { get; private set; } = ConnectionState.Disconnected;

    public string? LastError { get; private set; }

    public bool IsConnected => _tcpClient?.Connected == true;

    public async Task ConnectAsync(string host, int port, CancellationToken cancellationToken = default)
    {
        Disconnect();

        State = ConnectionState.Connecting;
        LastError = null;

        try
        {
            _tcpClient = new TcpClient();
            await _tcpClient.ConnectAsync(host, port, cancellationToken);
            State = ConnectionState.Connected;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            State = ConnectionState.Error;
            _tcpClient?.Dispose();
            _tcpClient = null;
            throw;
        }
    }

    public void Disconnect()
    {
        if (_tcpClient != null)
        {
            _tcpClient.Close();
            _tcpClient.Dispose();
            _tcpClient = null;
        }

        State = ConnectionState.Disconnected;
        LastError = null;
    }

    public async Task SendSplitTimeAsync(
        LapTime lapTime,
        DualTransponderSettings dualTransponder,
        Action<string>? logPacket = null,
        CancellationToken cancellationToken = default)
    {
        if (!IsConnected)
        {
            throw new InvalidOperationException("Not connected to FinishLynx");
        }

        await SendSinglePacketAsync(lapTime, logPacket, cancellationToken);

        if (dualTransponder.Enabled)
        {
            var delayMs = dualTransponder.DelayMilliseconds;
            await Task.Delay(TimeSpan.FromMilliseconds(delayMs), cancellationToken);

            var delayedLapTime = new LapTime(
                lapTime.RacerLane,
                lapTime.LapNumber,
                lapTime.TimeInSeconds,
                lapTime.Timestamp.AddMilliseconds(delayMs),
                lapTime.IsHalfLap);

            await SendSinglePacketAsync(delayedLapTime, logPacket, cancellationToken);
        }
    }

    private async Task SendSinglePacketAsync(
        LapTime lapTime,
        Action<string>? logPacket,
        CancellationToken cancellationToken)
    {
        var packet = _serializer.CreateSplitTimePacket(lapTime, useSyncOk: true);
        var packetData = _serializer.SerializePacket(packet);
        var packetString = System.Text.Encoding.UTF8.GetString(packetData).Trim();
        logPacket?.Invoke(packetString);

        if (_tcpClient?.Connected != true)
        {
            throw new InvalidOperationException("Connection lost");
        }

        var stream = _tcpClient.GetStream();
        await stream.WriteAsync(packetData.AsMemory(0, packetData.Length), cancellationToken);
    }

    public void Dispose() => Disconnect();
}
