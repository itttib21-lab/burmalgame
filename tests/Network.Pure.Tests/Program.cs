using System.Numerics;
using MellstroynostGame.Game;
using MellstroynostGame.Game.Characters;
using MellstroynostGame.Game.Maps;
using MellstroynostGame.Network;

int failures = 0;
void Check(string name, bool result) { if (!result) { Console.Error.WriteLine("FAIL " + name); failures++; } }
var characters = CharacterRegistry.CreateDefault(); var maps = ArenaRegistry.CreateDefault();
var palette = new ArenaPalette(new(1,2,3), new(2,3,4), new(3,4,5), new(4,5,6));
var arena = new ArenaBuilder("test", "test", ArenaSeason.Year2025, palette, "test", 1000, 700)
    .Spawn(.2f,.5f).Spawn(.3f,.5f).Spawn(.6f,.5f).Spawn(.8f,.5f).Spawn(.8f,.8f).Build();
maps.Register(arena);
var fake = new FakeServer();
using var host = new HostSession(7777, "Host", "arthur", arena, true, characters, maps, fake);
fake.Connect(42); fake.Deliver(42, "hello", new HelloPacket(Protocol.Version, "Alice", "fog")); host.Pump();
Check("handshake adds peer", host.Lobby.Players.Length == 2 && fake.Messages.Any(m => m.Type == "welcome"));
int aliceId = host.Lobby.Players.First(x => x.Name == "Alice").Id;
Check("not ready prevents start", !host.Start());
host.ToggleLanguage(); Check("room language toggles", !host.Lobby.FunnyLanguage); host.ToggleLanguage();
host.ToggleMode(); host.AddBot();
fake.Deliver(42, "ready", new ReadyPacket(true)); host.Pump();
Check("lobby team and ready", host.Lobby.Mode == MatchMode.Teams && host.Lobby.Players.All(p => p.Ready) && host.Lobby.Players.Length == 3);
ChatLine? line = null; host.ChatReceived += c => line = c;
fake.Deliver(42, "chat", new ChatPacket("Я иду на тебя, друг!")); host.Pump();
Check("chat translated exactly once", line?.Text == "Ч иду на тебч, друнность!");
Check("host starts", host.Start());
int abilities = 0, taunts = 0, damages = 0;
host.AbilityReceived += _ => abilities++; host.TauntReceived += _ => taunts++; host.DamageReceived += _ => damages++;
host.Step(1f / 60, new FighterInput(Vector2.Zero, new Vector2(500,350), Secondary: true, Taunt: true));
Check("ability and taunt events replicated", abilities > 0 && taunts > 0 && fake.Messages.Any(m => m.Type == "ability") && fake.Messages.Any(m => m.Type == "taunt"));
var fog = host.World!.Fighters.First(f => f.Id == host.Lobby.Players.First(p => p.Id == aliceId).FighterId);
fake.Deliver(42, "input", new InputPacket(1, Vector2.UnitX, new Vector2(900,350), false, true, false, false, false)); host.Pump();
for (int i = 0; i < 10; i++) host.Step(1f / 60, new FighterInput(Vector2.Zero, new Vector2(500,350)));
Check("authoritative movement and mimic", fog.Position.X > 300 && fog.DisplayCharacterId != "fog" && fog.DisplayName != "Alice");
var snapshot = fake.Messages.Last(m => m.Type == "snapshot").Value as MatchSnapshot;
Check("mimic replicated", snapshot?.Fighters.Any(f => f.Id == fog.Id && f.CharacterId != "fog" && f.DisplayName != "Alice") == true);
var hostFighter = host.LocalFighter!; fog.Position = hostFighter.Position + new Vector2(40, 0);
host.World.Area(hostFighter, 100, 1000);
Check("score counted once", host.Lobby.Players.Single(p => p.Id == host.LocalPlayerId).Kills == 1 && host.Lobby.Players.Single(p => p.Id == aliceId).Deaths == 1);
Check("damage event on fatal hit", damages > 0 && fake.Messages.Any(m => m.Type == "damage"));
Check("round finishes with one team", host.MatchFinished && host.WinnerTeam == hostFighter.Team);
fake.Deliver(42, "rematch", 0); host.Pump();
Check("client requests rematch", host.Lobby.Players.Single(p => p.Id == aliceId).WantsRematch);
var oldFighter = hostFighter;
Check("host starts rematch", host.Rematch() && host.Lobby.Round == 2 && !host.MatchFinished && !ReferenceEquals(host.LocalFighter, oldFighter) && host.Lobby.Players.All(p => !p.WantsRematch && p.Kills == 0));
int count = host.Lobby.Players.Length; int aliceFighter = host.Lobby.Players.Single(p => p.Id == aliceId).FighterId;
fake.Disconnect(42); host.Pump();
Check("disconnect cleanup", host.Lobby.Players.Length == count - 1 && host.World!.Fighters.All(f => f.Id != aliceFighter));
Check("disconnect ends round", host.MatchFinished);
var fake2 = new FakeServer();
using var twoPlayers = new HostSession(7778, "Host2", "arthur", arena, true, characters, maps, fake2);
fake2.Connect(99); fake2.Deliver(99, "hello", new HelloPacket(Protocol.Version, "Bob", "fog"));
fake2.Deliver(99, "ready", new ReadyPacket(true)); twoPlayers.Pump();
Check("two player match starts", twoPlayers.Start());
fake2.Disconnect(99); twoPlayers.Pump();
var finalWorld = twoPlayers.World;
Check("disconnect gives remaining player win", twoPlayers.MatchFinished && twoPlayers.WinnerTeam == twoPlayers.LocalFighter!.Team);
Check("rematch without opponent preserves finished world", !twoPlayers.Rematch() && ReferenceEquals(finalWorld, twoPlayers.World));
var roundTrip = Protocol.Read<InputPacket>(Protocol.Decode(Protocol.Encode("input", new InputPacket(7, new(1,0), new(3,4), true,false,false,false,false))));
Check("JSON vector roundtrip", roundTrip.Sequence == 7 && roundTrip.Aim == new Vector2(3,4));
var interpolator = new SnapshotInterpolator();
var fighter = new FighterState(1, Vector2.Zero, Vector2.UnitX, "arthur", "A", 20, 100, 100, false, 0, 0, 0, 0, true, 0, []);
MatchSnapshot Snap(long seq, float t, FighterState f) => new(seq, t, [f], [], [], [], []);
interpolator.Push(Snap(1, 1, fighter)); interpolator.Push(Snap(2, 1.1f, fighter with { Position = new(10,0) })); interpolator.Update(.05f);
Check("interpolates", Math.Abs(interpolator.Sample()!.Fighters[0].Position.X - 5) < .1f);
Check("drops out of order", !interpolator.Push(Snap(1, 1, fighter)));
interpolator.Push(Snap(3, 1.2f, fighter with { Position = new(300,0) }));
Check("teleport snaps", interpolator.Sample()!.Fighters[0].Position.X == 300);
Check("new round resets interpolation", interpolator.Push(Snap(4, 0, fighter with { Position = new(12,0) }) with { Round = 2 }) && interpolator.Sample()!.Fighters[0].Position.X == 12);
Check("reject stale round", !interpolator.Push(Snap(5, 2, fighter)));
var stream = new MemoryStream();
await FrameCodec.WriteAsync(stream, Protocol.Encode("chat", new ChatPacket("тест")));
await FrameCodec.WriteAsync(stream, Protocol.Encode("ready", new ReadyPacket(true)));
stream.Position = 0;
Check("consecutive framed packets", Protocol.Decode(await FrameCodec.ReadAsync(stream)).Type == "chat" &&
    Protocol.Read<ReadyPacket>(Protocol.Decode(await FrameCodec.ReadAsync(stream))).Ready);
try { await FrameCodec.ReadAsync(new MemoryStream(new byte[] { 0, 1, 0, 1 })); Check("reject oversized frame", false); }
catch (InvalidDataException) { }
try { await FrameCodec.ReadAsync(new MemoryStream(new byte[] { 0, 0, 0, 2, 1 })); Check("reject truncated frame", false); }
catch (EndOfStreamException) { }
if (failures > 0) return 1;
Console.WriteLine("All pure network tests passed.");
return 0;

sealed class FakeServer : IServerTransport
{
    private readonly Queue<NetEvent> _incoming = new();
    public List<(string Type, object Value)> Messages { get; } = new();
    public void Connect(int peer) => _incoming.Enqueue(new(NetEventKind.Connected, peer));
    public void Deliver<T>(int peer, string type, T payload) => _incoming.Enqueue(new(NetEventKind.Message, peer, Protocol.Decode(Protocol.Encode(type, payload))));
    public bool Poll(out NetEvent? ev) => _incoming.TryDequeue(out ev);
    public bool Send<T>(int peerId, string type, T value) { Messages.Add((type, value!)); return true; }
    public void Broadcast<T>(string type, T value) => Messages.Add((type, value!));
    public void Disconnect(int peerId) => _incoming.Enqueue(new(NetEventKind.Disconnected, peerId));
    public void Dispose() { }
}
