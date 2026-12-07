using System.Numerics;
using MellstroynostGame.Game;
using MellstroynostGame.Game.Characters;
using MellstroynostGame.Game.Maps;

int failures = 0;
void Check(string name, bool condition)
{
    if (condition) return;
    failures++;
    Console.Error.WriteLine("FAIL " + name);
}
void Tick(World world, Fighter fighter, FighterInput input, int count = 1)
{
    var inputs = new Dictionary<int, FighterInput> { [fighter.Id] = input };
    for (int i = 0; i < count; i++) world.Update(1f / 60, inputs);
}
var registry = ArenaRegistry.CreateDefault();
var maps = registry.All.ToArray();
Check("20 unique maps", maps.Length == 20 && maps.Select(m => m.Id).Distinct().Count() == 20);
Check("season groups", maps.Count(m => m.Season == ArenaSeason.Years2022To2024) == 2 &&
    maps.Count(m => m.Season == ArenaSeason.Year2025) == 9 && maps.Count(m => m.Season == ArenaSeason.Year2026) == 5 &&
    maps.Count(m => m.Season == ArenaSeason.NonCanon && m.Tag == "(?)") == 4);
Check("unique palettes", maps.Select(m => m.Palette).Distinct().Count() == 20);
foreach (var map in maps)
{
    Check(map.Id + " authored content", map.Walls.Count > 0 && map.Hazards.Count > 0 && map.Decorations.Count > 0 && map.Spawns.Count >= 5);
    var world = new World(map);
    foreach (Vector2 spawn in map.Spawns)
    {
        Check(map.Id + " authored spawn is free", world.IsFree(spawn, 30));
        Vector2 safe = world.FindFreePosition(spawn, 30);
        Check(map.Id + " safe spawn", world.IsFree(safe, 30));
    }
}
var palette = new ArenaPalette(new(1, 2, 3), new(2, 3, 4), new(3, 4, 5), new(4, 5, 6));
ArenaDefinition WallMap() => new ArenaBuilder("test", "Тест", ArenaSeason.Year2025, palette, "test", 1000, 700)
    .Wall(.4f, .15f, .02f, .5f).Spawn(.2f, .5f).Spawn(.7f, .5f).Build();
{
    var world = new World(WallMap());
    var f = new Mytya("player", 0, new(320, 300)); world.Add(f);
    Tick(world, f, new(Vector2.UnitX, new(700, 300)), 120);
    Check("movement stops at wall", f.Position.X <= 400 - f.Radius + .01f && world.IsFree(f.Position, f.Radius));
    Tick(world, f, new(Vector2.Zero, new(700, 300), Secondary: true), 20);
    Check("dash cannot cross wall", f.Position.X <= 400 - f.Radius + .01f && world.IsFree(f.Position, f.Radius));
    Check("blink/rewind destination in wall is relocated", world.IsFree(world.FindFreePosition(new(410, 300), 20), 20));
}
{
    var world = new World(WallMap());
    var spider = new Spider("shooter", 0, new(300, 300)); var victim = new Arthur("victim", 1, new(500, 300));
    world.Add(spider); world.Add(victim);
    Tick(world, spider, new(Vector2.Zero, victim.Position, Secondary: true), 100);
    Check("projectile blocked by wall", victim.Health == victim.MaxHealth && world.Projectiles.Count == 0);
    Check("line of sight blocked", !world.HasLineOfSight(spider.Position, victim.Position));
    world.Area(spider, 300, 50); Check("area blocked by wall", victim.Health == victim.MaxHealth);
}
{
    var rect = new MapRect(100, 100, 10, 100);
    Check("swept projectile cannot tunnel", MapGeometry.SegmentWallTime(new(0, 150), new(200, 150), 5, rect).HasValue);
    Check("rounded corner miss", !MapGeometry.SegmentWallTime(new(0, 90), new(200, 90), 5, rect).HasValue);
    Check("rounded corner hit", MapGeometry.SegmentWallTime(new(0, 97), new(200, 97), 5, rect).HasValue);
    Check("starting at contact and moving away is not blocked", !MapGeometry.SegmentWallTime(new(95, 150), new(60, 150), 5, rect).HasValue);
}
{
    var world = new World(WallMap());
    var bot = new Arthur("bot", 0, new(300, 300)); var goal = new Arthur("goal", 1, new(650, 300));
    world.Add(bot); world.Add(goal);
    for (int i = 0; i < 900; i++)
    {
        FighterInput intent = world.BotInput(bot);
        world.Update(1f / 60, new Dictionary<int, FighterInput>
        {
            [bot.Id] = new FighterInput(intent.Move, intent.Aim)
        });
    }
    Check("bot can navigate around wall", bot.Position.X > 460 && world.IsFree(bot.Position, bot.Radius));
}
{
    var milk = registry.Get("milk"); var world = new World(milk); Vector2 cocoon = milk.Hazards.First(h => h.Kind == HazardKind.Web).Center;
    var spider = new Spider("spider", 0, cocoon); var arthur = new Arthur("arthur", 1, cocoon); world.Add(spider); world.Add(arthur);
    world.Update(1f / 60, new Dictionary<int, FighterInput>());
    Check("cocoons spare spiders", !spider.HasEffect(EffectKind.Slow) && arthur.HasEffect(EffectKind.Slow));
}
{
    var map = new ArenaBuilder("money", "money", ArenaSeason.Year2025, palette, "money", 1000, 700)
        .Spawn(.5f, .5f).Hazard(HazardKind.Money, .5f, .5f, 40).Build();
    var first = new World(map); var f = new Arthur("f", 0, new(500, 350)); first.Add(f);
    first.Update(1f / 60, new Dictionary<int, FighterInput>());
    Check("money speed pickup", f.HasEffect(EffectKind.SpeedBoost) && !first.MapRuntime!.IsPickupAvailable(0, first.Time));
    var second = new World(map);
    Check("pickup state per match", second.MapRuntime!.IsPickupAvailable(0, second.Time));
}
{
    var map = new ArenaBuilder("traps", "traps", ArenaSeason.Year2025, palette, "traps", 1000, 700)
        .Spawn(.5f, .5f).Hazard(HazardKind.BarbedWire, .5f, .5f, 40).Build();
    var world = new World(map); var f = new Arthur("f", 0, new(500, 350)); world.Add(f);
    string? killer = null; world.Killed += e => killer = e.Killer;
    Tick(world, f, new(Vector2.Zero, new(600, 350)), 700);
    Check("environment can kill and reports source", !f.IsAlive && killer == "Проволока");
}
{
    var map = new ArenaBuilder("soap", "soap", ArenaSeason.Year2025, palette, "soap", 1000, 700)
        .Spawn(.5f, .5f).Hazard(HazardKind.Soap, .5f, .5f, 100).Build();
    var world = new World(map); var f = new Arthur("f", 0, new(500, 350)); world.Add(f);
    world.Update(1f / 60, new Dictionary<int, FighterInput>());
    Check("soap applies slippery", f.HasEffect(EffectKind.Slippery));
    f.Cleanse(); Check("cleanse clears slippery", !f.HasEffect(EffectKind.Slippery));
}
{
    var camera = new ArenaCamera(1200, 700);
    camera.Reset(new(0, 0), 1800, 1100);
    Check("camera starts clamped", camera.TopLeft == Vector2.Zero);
    camera.Update(new(1800, 1100), 1800, 1100, .1f);
    Check("camera smoothly follows within bounds", camera.TopLeft.X > 0 && camera.TopLeft.X < 600 && camera.TopLeft.Y > 0 && camera.TopLeft.Y < 400);
    camera.Reset(new(500, 350), 1000, 700);
    Check("small map centered", camera.TopLeft == new Vector2(-100, 0));
    Check("screen aim to world", camera.ScreenToWorld(new(100, 100)) == new Vector2(0, 100));
}
{
    var warning = new ArenaHazard(HazardKind.FallingObject, Vector2.Zero, 50);
    Check("warning precedes impact", ArenaRuntime.IsWarning(warning, 2.5f) && !ArenaRuntime.IsActive(warning, 2.5f) && ArenaRuntime.IsActive(warning, 3.1f));
}
{
    var open = new ArenaBuilder("camera3d", "camera3d", ArenaSeason.Year2025, palette, "", 1000, 700).Spawn(.5f, .3f).Build();
    var rig = new ThirdPersonRig(); Vector2 player = new(500, 200);
    rig.Reset(player, open);
    Check("3D camera faces map centre", Vector2.Dot(rig.Forward, new Vector2(0, 1)) > .99f);
    Check("3D forward movement relative to camera", Vector2.Distance(rig.Movement(0, 1), rig.Forward) < .001f);
    Vector3 view = new(rig.Forward.X, 0, rig.Forward.Y);
    Vector3 screenRight = Vector3.Normalize(Vector3.Cross(view, Vector3.UnitY));
    var right = rig.Movement(1, 0);
    Check("D moves screen-right, A screen-left", Vector3.Dot(new Vector3(right.X, 0, right.Y), screenRight) > .99f && Vector2.Distance(rig.Movement(-1, 0), -right) < .001f);
    float initialPitch = rig.Pitch; rig.Look(new Vector2(0, -20));
    Check("mouse up looks up", rig.Pitch > initialPitch);
    Check("3D diagonal movement normalized", Math.Abs(rig.Movement(1, 1).Length() - 1) < .001f);
    Vector2 aim = rig.Aim(open);
    float groundTime = -rig.Position.Y / rig.Direction.Y;
    Vector3 intersection = rig.Position + rig.Direction * groundTime;
    Check("reticle aims at floor", Vector2.Distance(aim, new Vector2(intersection.X, intersection.Z)) < .001f && Vector2.Dot(aim - player, rig.Forward) > 0);
    rig.Look(new Vector2(100, -50)); rig.UpdatePosition(player, open);
    Check("mouse right turns camera right", rig.Forward.X < -.2f && rig.Pitch < 0);
    var obstructed = new ArenaBuilder("camera-wall", "wall", ArenaSeason.Year2025, palette, "", 1000, 700)
        .Spawn(.5f, .3f).Wall(.4f, .14f, .25f, .03f).Build();
    rig.Reset(player, obstructed);
    Check("3D camera stops in front of wall", rig.Position.Z > obstructed.Walls[0].Bounds.Bottom);
    rig.Look(new Vector2(0, 500));
    float requestedPitch = rig.Pitch;
    rig.UpdatePosition(player, obstructed);
    float obstructedDirectionY = rig.Direction.Y;
    Check("reticle stays in front near wall", Vector2.Dot(rig.Aim(obstructed) - player, rig.Forward) >= 40);
    Check("camera collision does not alter requested pitch", Math.Abs(rig.Pitch - requestedPitch) < .0001f);
    rig.UpdatePosition(player, open);
    Check("view adjusts as camera backs away from wall", rig.Direction.Y > obstructedDirectionY && Math.Abs(rig.Pitch - requestedPitch) < .0001f);
    rig.UpdatePosition(player, obstructed);
    Check("previous requested pitch is restored near wall", Math.Abs(rig.Direction.Y - obstructedDirectionY) < .0001f && Math.Abs(rig.Pitch - requestedPitch) < .0001f);
    rig.Look(new Vector2(float.NaN, 1));
    Check("nonfinite mouse delta ignored", float.IsFinite(rig.Yaw) && float.IsFinite(rig.Pitch));
}
{
    var laneMap = new ArenaBuilder("target-change", "target-change", ArenaSeason.Year2025, palette, "", 1000, 700)
        .Wall(.60f, .20f, .04f, .60f).Spawn(.525f, .5357143f).Build();
    var world = new World(laneMap);
    var bot = new MellstroynostGame.Game.Characters.Arthur("route", 0, new Vector2(525, 375)); world.Add(bot);
    Vector2 upper = world.Navigate(bot, new Vector2(700, 70));
    Vector2 lower = world.Navigate(bot, new Vector2(700, 630));
    Check("navigation reroutes immediately when objective changes", upper.Y < -.9f && lower.Y > .9f);
}
if (failures != 0) return 1;
Console.WriteLine("All map tests passed.");
return 0;
