using System.Numerics;
using Canyon;
using MellstroynostGame.Game;
using MellstroynostGame.Game.Maps;
int failures = 0;
void Check(string name, bool condition) { if (!condition) { Console.Error.WriteLine("FAIL: " + name); failures++; } }
bool Near(float a, float b) => Math.Abs(a - b) < .001f;
var cfg = new PayloadConfig { movementSpeed = 10, roundSeconds = 5, checkpointBonusSeconds = 0 };
var path = new[] { new Vector2(0, 0), new Vector2(20, 0), new Vector2(20, 30) };
var p = new Payload(cfg, path);
p.Step(1, 0, 0);
Check("empty zone does not move", Near(p.Progress, 0) && Near(p.TimeRemaining, 4));
p.Step(1, 1, 1);
Check("contested freezes progress", p.Contested && !p.Moving && Near(p.Progress, 0));
p.Step(1, 2, 0);
Check("escorted movement", p.Moving && Near(p.Position.X, 10) && Near(p.Progress, .2f));
p.Step(2, 1, 0);
Check("turns around waypoint and enters overtime", p.Overtime && Near(p.Position.X, 20) && Near(p.Position.Y, 10));
p.Step(1, 1, 1);
Check("contested overtime", p.Overtime && p.Contested && Near(p.Position.Y, 10));
p.Step(2, 1, 0);
Check("delivery wins", p.Winner == 0 && Near(p.Progress, 1) && Near(p.Position.Y, 30));
p.Step(1, 0, 0);
Check("winner is immutable", p.Winner == 0);
var defense = new Payload(cfg, path);
defense.Step(5, 0, 1);
Check("defenders win on time with no attackers", defense.Winner == 1);
var overtime = new Payload(cfg, path);
overtime.Step(5, 1, 1); overtime.Step(.1f, 0, 1);
Check("overtime ends when attackers leave", overtime.Winner == 1);
var checkpointConfig = new PayloadConfig { movementSpeed = 10, roundSeconds = 4, checkpointBonusSeconds = 3 };
var checkpoints = new Payload(checkpointConfig, path);
checkpoints.Step(2, 1, 0);
Check("first checkpoint grants time", checkpoints.Checkpoints == 1 && Near(checkpoints.TimeRemaining, 5));
checkpoints.Step(2, 1, 0);
Check("second checkpoint grants time once", checkpoints.Checkpoints == 2 && Near(checkpoints.TimeRemaining, 6));
checkpoints.Step(.5f, 1, 0);
Check("checkpoints do not repeat", checkpoints.Checkpoints == 2 && Near(checkpoints.TimeRemaining, 5.5f));
var overtimeBonus = new Payload(new PayloadConfig { movementSpeed = 10, roundSeconds = 1, checkpointBonusSeconds = 3 }, path);
overtimeBonus.Step(2, 1, 0);
Check("checkpoint ends overtime by adding time", overtimeBonus.Checkpoints == 1 && Near(overtimeBonus.TimeRemaining, 3) && !overtimeBonus.Overtime);
try { _ = new Payload(cfg, new[] { Vector2.One, Vector2.One }); Check("zero length route rejected", false); } catch (ArgumentException) { }
try { new PayloadConfig { movementSpeed = 0 }.Validate(); Check("zero speed rejected", false); } catch (ArgumentOutOfRangeException) { }
foreach (var map in ArenaRegistry.CreateDefault().All)
{
    var world = new World(map); var route = PayloadRoute.Build(world, map, 25);
    Check(map.Id + " route found", route.Count >= 2);
    for (int i = 0; i < route.Count; i++)
    {
        Check(map.Id + " route point free", world.IsFree(route[i], 25));
        if (i > 0) Check(map.Id + " route segment clear", !world.FirstWallHit(route[i - 1], route[i], 25).HasValue);
    }
}
if (failures > 0) return 1;
Console.WriteLine("Payload rules and routes passed."); return 0;
