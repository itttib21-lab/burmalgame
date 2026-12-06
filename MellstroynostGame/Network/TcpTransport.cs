using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading.Channels;

namespace MellstroynostGame.Network;

public enum NetEventKind { Connected, Message, Disconnected }
public sealed record NetEvent(NetEventKind Kind, int PeerId, WireMessage? Packet = null, string? Reason = null);

/// <summary>Length-framed TCP. Socket tasks never touch game state; only Poll is called by the game thread.</summary>
internal sealed class TcpPeer : IDisposable
{
    private readonly TcpClient _client;
    private readonly CancellationTokenSource _stop = new();
    private readonly Channel<byte[]> _outgoing = Channel.CreateBounded<byte[]>(new BoundedChannelOptions(128)
    { SingleReader = true, SingleWriter = false, FullMode = BoundedChannelFullMode.Wait });
    private readonly Func<WireMessage, ValueTask> _onMessage;
    private readonly Action<string> _onClosed;
    private int _closed;
    public TcpPeer(TcpClient client, Func<WireMessage, ValueTask> onMessage, Action<string> onClosed)
    { _client = client; _client.NoDelay = true; _onMessage = onMessage; _onClosed = onClosed; }
    public void Start() { _ = ReadLoop(); _ = WriteLoop(); }
    public bool Send<T>(string type, T payload)
    {
        if (Volatile.Read(ref _closed) != 0) return false;
        byte[] bytes = Protocol.Encode(type, payload);
        if (bytes.Length == 0 || bytes.Length > Protocol.MaxFrameBytes || !_outgoing.Writer.TryWrite(bytes))
        { Close("Очередь отправки переполнена или пакет слишком велик"); return false; }
        return true;
    }
    private async Task ReadLoop()
    {
        try
        {
            var stream = _client.GetStream();
            while (!_stop.IsCancellationRequested)
            {
                byte[] data = await FrameCodec.ReadAsync(stream, _stop.Token);
                WireMessage packet = Protocol.Decode(data);
                if (string.IsNullOrEmpty(packet.Type) || packet.Type.Length > 32) throw new InvalidDataException("Invalid message type");
                await _onMessage(packet);
            }
        }
        catch (Exception e) when (e is IOException or SocketException or ObjectDisposedException or OperationCanceledException or JsonException or InvalidDataException or ChannelClosedException or InvalidOperationException)
        { Close(e.Message); }
    }
    private async Task WriteLoop()
    {
        try
        {
            var stream = _client.GetStream();
            await foreach (var bytes in _outgoing.Reader.ReadAllAsync(_stop.Token))
            {
                await FrameCodec.WriteAsync(stream, bytes, _stop.Token);
            }
        }
        catch (Exception e) when (e is IOException or SocketException or ObjectDisposedException or OperationCanceledException or ChannelClosedException or InvalidOperationException)
        { Close(e.Message); }
    }
    public void Close(string reason)
    {
        if (Interlocked.Exchange(ref _closed, 1) != 0) return;
        _stop.Cancel(); _outgoing.Writer.TryComplete(); _client.Close(); _onClosed(reason);
    }
    public void Dispose() => Close("Соединение закрыто");
}

public interface IServerTransport : IDisposable
{
    bool Poll(out NetEvent? ev);
    bool Send<T>(int peerId, string type, T value);
    void Broadcast<T>(string type, T value);
    void Disconnect(int peerId);
}

public sealed class TcpGameServer : IServerTransport
{
    private readonly TcpListener _listener;
    private readonly CancellationTokenSource _stop = new();
    private readonly ConcurrentDictionary<int, TcpPeer> _peers = new();
    private readonly Channel<NetEvent> _events = Channel.CreateBounded<NetEvent>(new BoundedChannelOptions(4096)
    { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });
    private int _nextId;
    public TcpGameServer(int port, IPAddress? bindAddress = null)
    {
        if (port is < 1 or > 65535) throw new ArgumentOutOfRangeException(nameof(port));
        bindAddress ??= IPAddress.Any;
        if (bindAddress.AddressFamily != AddressFamily.InterNetwork) throw new ArgumentException("Адрес сервера должен быть IPv4", nameof(bindAddress));
        _listener = new TcpListener(bindAddress, port); _listener.Start(); _ = AcceptLoop();
    }
    private async Task AcceptLoop()
    {
        try
        {
            while (!_stop.IsCancellationRequested)
            {
                TcpClient client = await _listener.AcceptTcpClientAsync(_stop.Token);
                if (_peers.Count >= Protocol.MaxPlayers - 1) { client.Close(); continue; }
                int id = Interlocked.Increment(ref _nextId);
                TcpPeer peer;
                try
                {
                    peer = new TcpPeer(client,
                        p => _events.Writer.WriteAsync(new(NetEventKind.Message, id, p), _stop.Token),
                        reason => { _peers.TryRemove(id, out _); _ = PostClosed(new(NetEventKind.Disconnected, id, Reason: reason)); });
                }
                catch (Exception e) when (e is SocketException or ObjectDisposedException or InvalidOperationException)
                { client.Dispose(); continue; }
                _peers[id] = peer;
                await _events.Writer.WriteAsync(new(NetEventKind.Connected, id), _stop.Token);
                peer.Start();
            }
        }
        catch (Exception e) when (e is OperationCanceledException or SocketException or ObjectDisposedException or ChannelClosedException) { }
    }
    private async Task PostClosed(NetEvent ev)
    {
        try { await _events.Writer.WriteAsync(ev, _stop.Token); }
        catch (Exception e) when (e is OperationCanceledException or ChannelClosedException) { }
    }
    public bool Poll(out NetEvent? evt) => _events.Reader.TryRead(out evt);
    public bool Send<T>(int peerId, string type, T value) => _peers.TryGetValue(peerId, out var p) && p.Send(type, value);
    public void Broadcast<T>(string type, T value) { foreach (var p in _peers.Values) p.Send(type, value); }
    public void Disconnect(int peerId) { if (_peers.TryGetValue(peerId, out var p)) p.Close("Отключено сервером"); }
    public void Dispose()
    {
        _stop.Cancel(); _listener.Stop(); foreach (var p in _peers.Values) p.Dispose(); _events.Writer.TryComplete();
    }
}

public sealed class TcpGameClient : IDisposable
{
    private readonly CancellationTokenSource _stop = new();
    private readonly Channel<NetEvent> _events = Channel.CreateBounded<NetEvent>(new BoundedChannelOptions(4096)
    { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });
    private volatile TcpPeer? _peer;
    private volatile TcpClient? _connecting;
    public TcpGameClient(string address, int port)
    {
        if (!IPAddress.TryParse(address, out var ip) || ip.AddressFamily != AddressFamily.InterNetwork)
            throw new ArgumentException("Введите IPv4-адрес", nameof(address));
        if (port is < 1 or > 65535) throw new ArgumentOutOfRangeException(nameof(port));
        _ = Connect(ip, port);
    }
    private async Task Connect(IPAddress ip, int port)
    {
        var socket = new TcpClient(ip.AddressFamily); _connecting = socket;
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            await socket.ConnectAsync(ip, port, timeout.Token);
            if (_stop.IsCancellationRequested) { socket.Close(); return; }
            var peer = new TcpPeer(socket,
                p => _events.Writer.WriteAsync(new(NetEventKind.Message, 0, p), _stop.Token),
                reason => { _ = PostClosed(new(NetEventKind.Disconnected, 0, Reason: reason)); });
            _peer = peer;
            await _events.Writer.WriteAsync(new(NetEventKind.Connected, 0), _stop.Token);
            peer.Start();
        }
        catch (Exception e) when (e is SocketException or OperationCanceledException or ObjectDisposedException or ChannelClosedException or InvalidOperationException)
        { socket.Close(); if (!_stop.IsCancellationRequested) _events.Writer.TryWrite(new(NetEventKind.Disconnected, 0, Reason: e.Message)); }
    }
    private async Task PostClosed(NetEvent ev)
    {
        try { await _events.Writer.WriteAsync(ev, _stop.Token); }
        catch (Exception e) when (e is OperationCanceledException or ChannelClosedException) { }
    }
    public bool Poll(out NetEvent? evt) => _events.Reader.TryRead(out evt);
    public bool Send<T>(string type, T value) => _peer?.Send(type, value) ?? false;
    public void Dispose() { _stop.Cancel(); _connecting?.Close(); _peer?.Dispose(); _events.Writer.TryComplete(); }
}
