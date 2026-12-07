using System.Net;
using System.Net.Sockets;
using System.Numerics;
using MellstroynostGame.Game;
using MellstroynostGame.Game.Characters;
using MellstroynostGame.Game.Maps;
using MellstroynostGame.Network;

int errors = 0;
void Check(string title, bool condition) { if (!condition) { errors++; Console.Error.WriteLine("FAIL " + title); } }
int Port()
{
    var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
    int port = ((IPEndPoint)listener.LocalEndpoint).Port; listener.Stop(); return port;
}
var characters = CharacterRegistry.CreateDefault(); var maps = ArenaRegistry.CreateDefault();
var palette = new ArenaPalette(new(1, 2, 3), new(2, 3, 4), new(3, 4, 5), new(4, 5, 6));
var arena = new ArenaBuilder("test_net", "test", ArenaSeason.Year2025, palette, "test", 1000, 700)
    .Spawn(.2f, .5f).Spawn(.3f, .5f).Spawn(.6f, .5f).Spawn(.8f, .5f).Spawn(.8f, .8f).Build();
maps.Register(arena);
try { using var invalid = new TcpGameServer(Port(), IPAddress.IPv6Loopback); Check("reject IPv6 bind", false); }
catch (ArgumentException) { Check("reject IPv6 bind", true); }
int port = Port();
using var host = new HostSession(port, "Host", "arthur", arena, true, characters, maps, bindAddress: IPAddress.Loopback);
using var first = new ClientSession("127.0.0.1", port, "Alice", "fog");
using var second = new ClientSession("127.0.0.1", port, "Bob", "spider");
async Task<bool> WaitUntil(Func<bool> condition, int maxMs = 5000)
{
    var until = DateTime.UtcNow.AddMilliseconds(maxMs);
    while (DateTime.UtcNow < until)
    {
        host.Pump(); first.Pump(); second.Pump();
        if (condition()) return true;
        await Task.Delay(10);
    }
    return false;
}
Check("handshake and lobby", await WaitUntil(() => first.Lobby?.Players.Length == 3 && second.Lobby?.Players.Length == 3 && first.PlayerId != 0 && second.PlayerId != 0));
host.ToggleMode(); host.AddBot();
Check("teams and bot sync", await WaitUntil(() => first.Lobby?.Players.Length == 4 && first.Lobby.Mode == MatchMode.Teams));
// Connection order is asynchronous; use FFA for the kill test so Alice is always an enemy.
host.ToggleMode();
Check("free-for-all sync", await WaitUntil(() => first.Lobby?.Mode == MatchMode.FreeForAll && second.Lobby?.Mode == MatchMode.FreeForAll));
first.Ready(true); second.Ready(true);
Check("ready sync", await WaitUntil(() => host.Lobby.Players.All(p => p.Ready)));
Check("host starts authoritative world", host.Start() && host.World != null);
Check("match state arrives", await WaitUntil(() => first.Lobby?.Started == true && first.Interpolator.Latest != null));
ChatLine? chat = null; second.ChatReceived += line => chat = line;
first.Chat("Я иду на тебя, друг!");
Check("translated chat broadcast exactly once", await WaitUntil(() => chat != null) && chat!.Text == "Ч иду на тебч, друнность!");
var fogSlot = host.Lobby.Players.First(p => p.Id == first.PlayerId);
var fog = host.World!.Fighters.First(f => f.Id == fogSlot.FighterId);
first.Input(new FighterInput(Vector2.UnitX, new Vector2(900, 350), Secondary: true));
await Task.Delay(100); host.Pump();
for (int i = 0; i < 10; i++) host.Step(1f / 60, new FighterInput(Vector2.Zero, new Vector2(500, 350)));
Check("fog mimic authoritative", fog.DisplayCharacterId != "fog" && fog.DisplayName != "Alice");
Check("mimic state replicated", await WaitUntil(() => first.Interpolator.Latest?.Fighters.Any(f => f.Id == fog.Id && f.CharacterId != "fog" && f.DisplayName != "Alice") == true));
var hostFighter = host.LocalFighter!;
foreach (var other in host.World!.Fighters.Where(f => f != hostFighter && f != fog)) other.Position = new Vector2(850, 600);
fog.Position = hostFighter.Position + new Vector2(40, 0);
host.World.Area(hostFighter, 100, 1000);
for (int i = 0; i < 5; i++) host.Step(1f / 60, new FighterInput(Vector2.Zero, new Vector2(500, 350)));
Check("kill/death score authoritative", host.Lobby.Players.First(p => p.Id == host.LocalPlayerId).Kills == 1 && host.Lobby.Players.First(p => p.Id == first.PlayerId).Deaths == 1);
Check("score replicated", await WaitUntil(() => second.Interpolator.Latest?.Scores.Any(s => s.Id == host.LocalPlayerId && s.Kills == 1) == true));
second.Dispose();
Check("disconnect removes player", await WaitUntil(() => host.Lobby.Players.All(p => p.Id != second.PlayerId)));

// Out-of-order snapshots and teleport are not interpolated through walls.
var interp = new SnapshotInterpolator();
var p1 = new FighterState(1, Vector2.Zero, Vector2.UnitX, "arthur", "A", 20, 100, 100, false, 0, 0, 0, 0, true, 0, []);
MatchSnapshot Snapshot(long seq, float time, FighterState f) => new(seq, time, [f], [], [], [], []);
Check("interpolator accepts first", interp.Push(Snapshot(1, 1, p1)));
Check("interpolator accepts second", interp.Push(Snapshot(2, 1.1f, p1 with { Position = new Vector2(10, 0) })));
interp.Update(.05f);
Check("interpolates", Math.Abs(interp.Sample()!.Fighters[0].Position.X - 5) < .1f);
Check("rejects old sequence", !interp.Push(Snapshot(1, 1, p1)));
interp.Push(Snapshot(3, 1.2f, p1 with { Position = new Vector2(300, 0) }));
Check("blink snaps", interp.Sample()!.Fighters[0].Position.X == 300);
Check("clean name and message", Protocol.CleanText(" a\n\tb ", 16) == "ab");

if (errors > 0) return 1;
Console.WriteLine("All network tests passed.");
return 0;
