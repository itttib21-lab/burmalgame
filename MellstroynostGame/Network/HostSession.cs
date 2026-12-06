using System.Net;
using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using MellstroynostGame.Game;
using MellstroynostGame.Game.AI;
using MellstroynostGame.Game.Characters;
using MellstroynostGame.Game.Maps;
using MellstroynostGame.Language;

namespace MellstroynostGame.Network;

/// <summary>All members except the socket transport are called exclusively on the game thread.</summary>
public sealed class HostSession : IDisposable
{
    private sealed class Slot(int id, int peer, string name, string character, bool bot)
    {
        public int Id = id, Peer = peer, FighterId, Kills, Deaths, Team;
        public string Name = name, Character = character;
        public bool Bot = bot, Ready = bot || peer == 0, WantsRematch;
        public Fighter? Fighter;
        public FighterInput Input;
        public long Sequence = -1;
        public float LastInputTime;
        public double LastChatTime = -10;
        public bool Secondary, Ability, Ultimate, Taunt;
    }
    private readonly IServerTransport _server;
    private readonly CharacterRegistry _characters;
    private readonly ArenaRegistry _maps;
    private readonly List<Slot> _slots = new();
    private readonly Dictionary<int, double> _lastSeen = new();
    private readonly BotController _bots = new();
    private readonly BurmaldaTranslator _translator = new();
    private int _nextPlayer = 1;
    private long _snapshotSequence;
    private int _round, _roundParticipants;
    private float _snapshotTimer;
    public World? World { get; private set; }
    public bool Started => World != null;
    public ArenaDefinition Map { get; private set; }
    public MatchMode Mode { get; private set; } = MatchMode.FreeForAll;
    public bool FunnyLanguage { get; private set; }
    public int LocalPlayerId { get; }
    public string Notice { get; private set; } = "";
    public event Action<ChatLine>? ChatReceived;
    public event Action<KillEvent>? KillReceived;
    public event Action<DamageEvent>? DamageReceived;
    public event Action<AbilityEvent>? AbilityReceived;
    public event Action<TauntEvent>? TauntReceived;
    public bool MatchFinished => World != null && _roundParticipants >= 2 && ActiveTeams.Length <= 1;
    public int WinnerTeam => MatchFinished && ActiveTeams.Length == 1 ? ActiveTeams[0] : -1;
    private int[] ActiveTeams => _slots.Where(s => s.Fighter?.IsAlive == true).Select(s => s.Team).Distinct().ToArray();

    public HostSession(int port, string name, string character, ArenaDefinition map, bool funny, CharacterRegistry characters, ArenaRegistry maps, IServerTransport? transport = null, IPAddress? bindAddress = null)
    {
        name = Protocol.CleanText(name, Protocol.MaxName);
        if (name.Length == 0 || !characters.All.Any(c => c.Id == character)) throw new ArgumentException("Укажите ник и персонажа");
        _characters = characters; _maps = maps; Map = map; FunnyLanguage = funny;
        _server = transport ?? new TcpGameServer(port, bindAddress);
        var host = new Slot(_nextPlayer++, 0, name, character, false);
        _slots.Add(host); LocalPlayerId = host.Id;
        UpdateTeams();
    }
    private static double Now => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
    private Slot? ByPeer(int peer) => _slots.Find(s => s.Peer == peer && !s.Bot);
    private Slot Local => _slots.First(s => s.Id == LocalPlayerId);
    private void UpdateTeams() { for (int i = 0; i < _slots.Count; i++) _slots[i].Team = Mode == MatchMode.Teams ? i % 2 : _slots[i].Id; }
    public LobbyPacket Lobby => new(Map.Id, Mode, FunnyLanguage, Started, _slots.Select(ToLobby).ToArray(), _round);
    private static LobbyPlayer ToLobby(Slot s) => new(s.Id, s.Name, s.Character, s.Ready, s.Bot, s.Team, s.FighterId, s.Kills, s.Deaths, s.WantsRematch);
    private void SendLobby() => _server.Broadcast("lobby", Lobby);
    public void SelectCharacter(string character)
    {
        if (Started || !_characters.All.Any(c => c.Id == character)) return;
        Local.Character = character; Local.Ready = false; SendLobby();
    }
    private void ResetReady() { foreach (var s in _slots.Where(s => !s.Bot && s.Id != LocalPlayerId)) s.Ready = false; }
    public void ToggleMode() { if (Started) return; Mode = Mode == MatchMode.Teams ? MatchMode.FreeForAll : MatchMode.Teams; UpdateTeams(); ResetReady(); SendLobby(); }
    public void SelectMap(string mapId)
    {
        if (Started) return;
        try { Map = _maps.Get(mapId); ResetReady(); SendLobby(); } catch (KeyNotFoundException) { }
    }
    public void AddBot()
    {
        if (Started || _slots.Count >= Protocol.MaxPlayers) return;
        var choices = _characters.All.ToArray(); int id = _nextPlayer++;
        string name = $"Бот-{id}";
        while (_slots.Any(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase))) name += "_";
        _slots.Add(new Slot(id, -id, name, choices[(id - 1) % choices.Length].Id, true));
        UpdateTeams(); SendLobby();
    }
    public void ToggleLanguage() { if (!Started) { FunnyLanguage = !FunnyLanguage; SendLobby(); } }
    public void ToggleReady() { if (!Started) { Local.Ready = !Local.Ready; SendLobby(); } }
    public void Pump()
    {
        int count = 0;
        while (count++ < 1024 && _server.Poll(out var ev) && ev != null)
        {
            if (ev.Kind == NetEventKind.Connected) { _lastSeen[ev.PeerId] = Now; continue; }
            if (ev.Kind == NetEventKind.Disconnected)
            {
                _lastSeen.Remove(ev.PeerId); var gone = ByPeer(ev.PeerId);
                if (gone != null) { if (gone.Fighter != null) World?.Remove(gone.Fighter); _slots.Remove(gone); if (!Started) UpdateTeams(); SendLobby(); }
                continue;
            }
            _lastSeen[ev.PeerId] = Now;
            try { if (ev.Packet != null) Handle(ev.PeerId, ev.Packet); }
            catch (Exception e) when (e is JsonException or InvalidOperationException or ArgumentException or NullReferenceException or OverflowException)
            { _server.Disconnect(ev.PeerId); }
        }
        foreach (var peer in _lastSeen.Where(x => Now - x.Value > 15).Select(x => x.Key).ToArray())
        { _lastSeen.Remove(peer); _server.Disconnect(peer); }
    }
    private void Handle(int peer, WireMessage packet)
    {
        var slot = ByPeer(peer);
        if (packet.Type == "hello")
        {
            if (slot != null || Started || _slots.Count >= Protocol.MaxPlayers) { _server.Disconnect(peer); return; }
            var hello = Protocol.Read<HelloPacket>(packet); string name = Protocol.CleanText(hello.Name, Protocol.MaxName);
            if (hello.Version != Protocol.Version || name.Length == 0 || !_characters.All.Any(c => c.Id == hello.CharacterId) ||
                _slots.Any(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)))
            { _server.Send(peer, "error", new ErrorPacket("Версия, ник или персонаж не подходят; ники должны быть уникальны.")); return; }
            var added = new Slot(_nextPlayer++, peer, name, hello.CharacterId, false); _slots.Add(added); UpdateTeams();
            _server.Send(peer, "welcome", new WelcomePacket(added.Id)); SendLobby(); return;
        }
        if (slot == null) { _server.Disconnect(peer); return; }
        switch (packet.Type)
        {
            case "ping": break;
            case "select" when !Started:
                var selection = Protocol.Read<SelectionPacket>(packet);
                if (_characters.All.Any(c => c.Id == selection.CharacterId)) { slot.Character = selection.CharacterId; slot.Ready = false; SendLobby(); }
                break;
            case "ready" when !Started: slot.Ready = Protocol.Read<ReadyPacket>(packet).Ready; SendLobby(); break;
            case "chat": SendChat(slot, Protocol.Read<ChatPacket>(packet).Text); break;
            case "rematch" when MatchFinished:
                slot.WantsRematch = true; SendLobby(); break;
            case "input" when Started:
                var input = Protocol.Read<InputPacket>(packet);
                if (input.Sequence <= slot.Sequence || !Finite(input.Move) || !Finite(input.Aim)) break;
                slot.Sequence = input.Sequence;
                Vector2 aim = new(Math.Clamp(input.Aim.X, 0, World!.Width), Math.Clamp(input.Aim.Y, 0, World.Height));
                slot.Input = new FighterInput(Math2D.ClampLength(input.Move, 1), aim, input.Primary);
                slot.Secondary |= input.Secondary; slot.Ability |= input.Ability; slot.Ultimate |= input.Ultimate; slot.Taunt |= input.Taunt;
                slot.LastInputTime = World.Time;
                break;
        }
    }
    private static bool Finite(Vector2 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && MathF.Abs(v.X) < 100000 && MathF.Abs(v.Y) < 100000;
    public void SendChat(string text) => SendChat(Local, text);
    private void SendChat(Slot slot, string? text)
    {
        string clean = Protocol.CleanText(text, Protocol.MaxChat);
        if (clean.Length == 0 || Now - slot.LastChatTime < .5) return;
        slot.LastChatTime = Now;
        string translated = _translator.Translate(clean, FunnyLanguage ? LanguageMode.Hybrid : LanguageMode.Russian);
        var line = new ChatLine(slot.Name, translated);
        _server.Broadcast("chat", line); ChatReceived?.Invoke(line);
    }
    public bool Start()
    {
        if (Started) return false;
        if (_slots.Any(p => !p.Ready)) { Notice = "Все игроки должны быть готовы"; return false; }
        if (_slots.Count < 2) { Notice = "Для матча нужно минимум два участника"; return false; }
        _round++;
        _roundParticipants = _slots.Count;
        foreach (var slot in _slots)
        {
            slot.Kills = slot.Deaths = 0; slot.WantsRematch = false;
            slot.Input = default; slot.Secondary = slot.Ability = slot.Ultimate = slot.Taunt = false;
            // Input sequence is monotonic over the connection, including across rounds.
        }
        var world = new World(Map);
        for (int i = 0; i < _slots.Count; i++)
        {
            var slot = _slots[i];
            Vector2 spawn = i < Map.Spawns.Count ? Map.Spawns[i] : new Vector2(Map.Width * .1f, Map.Height * .8f);
            slot.Fighter = _characters.Create(slot.Character, slot.Name, slot.Team, spawn);
            world.Add(slot.Fighter); slot.FighterId = slot.Fighter.Id; slot.LastInputTime = 0;
        }
        world.Killed += kill =>
        {
            var victim = _slots.Find(s => s.FighterId == kill.VictimId);
            var killer = _slots.Find(s => s.FighterId == kill.KillerId);
            if (victim != null) victim.Deaths++;
            if (killer != null && victim != null && killer != victim) killer.Kills++;
            _server.Broadcast("kill", kill); KillReceived?.Invoke(kill);
        };
        world.Damaged += e => { _server.Broadcast("damage", e); DamageReceived?.Invoke(e); };
        world.AbilityUsed += e => { _server.Broadcast("ability", e); AbilityReceived?.Invoke(e); };
        world.Taunted += e => { _server.Broadcast("taunt", e); TauntReceived?.Invoke(e); };
        World = world; Notice = ""; _snapshotTimer = 0; SendLobby(); BroadcastSnapshot(); return true;
    }
    public bool Rematch()
    {
        if (!MatchFinished) return false;
        if (_slots.Count < 2) { Notice = "Для реванша нужно минимум два участника"; return false; }
        World = null;
        return Start();
    }
    public Fighter? LocalFighter => Local.Fighter;
    public void Step(float dt, FighterInput local)
    {
        if (World == null) return;
        if (MatchFinished)
        {
            _snapshotTimer += dt;
            if (_snapshotTimer >= 1f / 15) { _snapshotTimer = 0; BroadcastSnapshot(); }
            return;
        }
        var inputs = new Dictionary<int, FighterInput>();
        foreach (var slot in _slots)
        {
            if (slot.Fighter == null || !slot.Fighter.IsAlive) continue;
            FighterInput command;
            if (slot.Id == LocalPlayerId) command = local;
            else if (slot.Bot) command = _bots.Decide(World, slot.Fighter);
            else
            {
                bool stale = World.Time - slot.LastInputTime > .5f;
                command = stale ? new FighterInput(Vector2.Zero, slot.Fighter.Position + slot.Fighter.Facing) :
                    slot.Input with { Secondary = slot.Secondary, Ability = slot.Ability, Ultimate = slot.Ultimate, Taunt = slot.Taunt };
                slot.Secondary = slot.Ability = slot.Ultimate = slot.Taunt = false;
            }
            inputs[slot.Fighter.Id] = command;
        }
        World.Update(dt, inputs);
        _snapshotTimer += dt;
        if (_snapshotTimer >= 1f / 15) { _snapshotTimer -= 1f / 15; BroadcastSnapshot(); }
    }
    private void BroadcastSnapshot()
    {
        if (World != null) _server.Broadcast("snapshot", SnapshotBuilder.Create(World, ++_snapshotSequence, Lobby.Players, _round, MatchFinished, WinnerTeam));
    }
    public void Dispose() => _server.Dispose();
}
