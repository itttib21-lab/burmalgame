using System.Diagnostics;
using System.Numerics;
using System.Text.Json;

namespace MellstroynostGame.Network;

/// <summary>Called from the game thread; transport callbacks are marshalled to its bounded queue.</summary>
public sealed class ClientSession : IDisposable
{
    private readonly TcpGameClient _transport;
    private readonly HelloPacket _hello;
    private long _inputSequence;
    private double _lastPing;
    public int PlayerId { get; private set; }
    public LobbyPacket? Lobby { get; private set; }
    public SnapshotInterpolator Interpolator { get; } = new();
    public bool Connected { get; private set; }
    public string Status { get; private set; } = "Подключение...";
    public event Action<ChatLine>? ChatReceived;
    public event Action<MellstroynostGame.Game.KillEvent>? KillReceived;
    public event Action<MellstroynostGame.Game.DamageEvent>? DamageReceived;
    public event Action<MellstroynostGame.Game.AbilityEvent>? AbilityReceived;
    public event Action<MellstroynostGame.Game.TauntEvent>? TauntReceived;
    public ClientSession(string address, int port, string name, string character)
    {
        name = Protocol.CleanText(name, Protocol.MaxName);
        if (name.Length == 0) throw new ArgumentException("Укажите никнейм");
        _hello = new(Protocol.Version, name, character);
        _transport = new TcpGameClient(address, port);
    }
    public void Pump()
    {
        int count = 0;
        while (count++ < 1024 && _transport.Poll(out var ev) && ev != null)
        {
            if (ev.Kind == NetEventKind.Connected) { Connected = true; Status = "Ожидание сервера..."; _transport.Send("hello", _hello); continue; }
            if (ev.Kind == NetEventKind.Disconnected) { Connected = false; Status = "Отключено: " + ev.Reason; continue; }
            try
            {
                if (ev.Packet == null) continue;
                switch (ev.Packet.Type)
                {
                    case "welcome": PlayerId = Protocol.Read<WelcomePacket>(ev.Packet).PlayerId; Status = "Подключено"; break;
                    case "lobby" when PlayerId != 0:
                        var lobby = Protocol.Read<LobbyPacket>(ev.Packet);
                        if (lobby.Players is { Length: <= Protocol.MaxPlayers } &&
                            !string.IsNullOrEmpty(lobby.MapId) && lobby.MapId.Length <= 64 && Enum.IsDefined(lobby.Mode) &&
                            lobby.Players.All(p => p != null && p.Id > 0 && p.Name is { Length: <= Protocol.MaxName } && p.CharacterId is { Length: <= 64 }) &&
                            lobby.Players.Select(p => p.Id).Distinct().Count() == lobby.Players.Length) Lobby = lobby;
                        break;
                    case "snapshot" when PlayerId != 0:
                        var snap = Protocol.Read<MatchSnapshot>(ev.Packet);
                        if (snap.Fighters is { Length: <= 32 } && snap.Projectiles is { Length: <= 512 } &&
                            snap.Pulses is { Length: <= 512 } && snap.Scores is { Length: <= Protocol.MaxPlayers } && snap.PickupsAvailable is { Length: <= 128 } &&
                            float.IsFinite(snap.Time) && snap.Time >= 0 &&
                            snap.Fighters.All(f => f != null && f.Id > 0 && Finite(f.Position) && Finite(f.Facing) &&
                                float.IsFinite(f.Radius) && f.Radius is > 0 and < 500 && float.IsFinite(f.Health) && float.IsFinite(f.MaxHealth) &&
                                f.DisplayName is { Length: <= 64 } && f.CharacterId is { Length: <= 64 } && f.Effects is { Length: <= 32 }) &&
                            snap.Fighters.Select(f => f.Id).Distinct().Count() == snap.Fighters.Length &&
                            snap.Projectiles.All(p => p != null && p.Id > 0 && Finite(p.Position) && float.IsFinite(p.Radius) && p.Radius is > 0 and < 100) &&
                            snap.Projectiles.Select(p => p.Id).Distinct().Count() == snap.Projectiles.Length &&
                            snap.Pulses.All(p => p != null && Finite(p.Position) && float.IsFinite(p.Radius) && p.Radius is > 0 and < 1000) &&
                            snap.Scores.All(p => p != null && p.Id > 0 && p.Name is { Length: <= Protocol.MaxName })) Interpolator.Push(snap);
                        break;
                    case "chat": ChatReceived?.Invoke(Protocol.Read<ChatLine>(ev.Packet)); break;
                    case "kill": KillReceived?.Invoke(Protocol.Read<MellstroynostGame.Game.KillEvent>(ev.Packet)); break;
                    case "damage": DamageReceived?.Invoke(Protocol.Read<MellstroynostGame.Game.DamageEvent>(ev.Packet)); break;
                    case "ability": AbilityReceived?.Invoke(Protocol.Read<MellstroynostGame.Game.AbilityEvent>(ev.Packet)); break;
                    case "taunt": TauntReceived?.Invoke(Protocol.Read<MellstroynostGame.Game.TauntEvent>(ev.Packet)); break;
                    case "error": Status = Protocol.Read<ErrorPacket>(ev.Packet).Message; _transport.Dispose(); Connected = false; break;
                }
            }
            catch (Exception e) when (e is JsonException or InvalidOperationException or ArgumentException or NullReferenceException or OverflowException)
            { Status = "Ошибка протокола"; _transport.Dispose(); Connected = false; }
        }
        double now = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
        if (Connected && PlayerId != 0 && now - _lastPing >= 2) { _transport.Send("ping", 0); _lastPing = now; }
    }
    private static bool Finite(Vector2 p) => float.IsFinite(p.X) && float.IsFinite(p.Y) && MathF.Abs(p.X) < 100000 && MathF.Abs(p.Y) < 100000;
    public void Select(string id) => _transport.Send("select", new SelectionPacket(id));
    public void Ready(bool ready) => _transport.Send("ready", new ReadyPacket(ready));
    public void RequestRematch() => _transport.Send("rematch", 0);
    public void Chat(string text) => _transport.Send("chat", new ChatPacket(Protocol.CleanText(text, Protocol.MaxChat)));
    public void Input(MellstroynostGame.Game.FighterInput input) => _transport.Send("input", new InputPacket(++_inputSequence,
        input.Move, input.Aim, input.Primary, input.Secondary, input.Ability, input.Ultimate, input.Taunt));
    public void Dispose() => _transport.Dispose();
}
