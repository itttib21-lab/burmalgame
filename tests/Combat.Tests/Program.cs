using System.Numerics;
using MellstroynostGame.Game;
using MellstroynostGame.Game.Characters;

int failures = 0;
void Check(string name, bool condition)
{
    if (condition) return;
    failures++;
    Console.Error.WriteLine("FAIL " + name);
}
const float dt = 1f / 60;
void Tick(World w, Fighter f, FighterInput input) => w.Update(dt, new Dictionary<int, FighterInput> { [f.Id] = input });
void Wait(World w, int ticks) { for (int i = 0; i < ticks; i++) w.Update(dt, new Dictionary<int, FighterInput>()); }

var registry = CharacterRegistry.CreateDefault();
Check("five heroes", registry.All.Count() == 5 && registry.All.All(x => x.Tag == "(!)"));
registry.Register(new("test", "Test", "City", CharacterStatus.Unclear, (n, t, p) => new Spider(n, t, p)));
Check("registry supports other tags", registry.All.Last().Tag == "(#)");
try { registry.Register(registry.All.First()); Check("duplicate registration", false); } catch (ArgumentException) { }

{
    var w = new World(); var a = new Arthur("a", 1, new(100, 100)); var b = new Mytya("b", 2, new(150, 100));
    var ally = new Mytya("ally", 1, new(150, 110)); w.Add(a); w.Add(b); w.Add(ally);
    Tick(w, a, new(Vector2.Zero, b.Position, Primary: true));
    Check("melee damages enemy not ally", b.Health == 96 && ally.Health == 120);
    Tick(w, a, new(Vector2.Zero, b.Position, Primary: true));
    Check("cooldown prevents attack spam", b.Health == 96);
    Wait(w, 45);
    Tick(w, b, new(Vector2.Zero, a.Position, Taunt: true));
    Check("rage from taunt", a.Rage > 0 && a.DamageMultiplier > 1);
    float before = b.Health;
    Tick(w, a, new(Vector2.Zero, b.Position, Primary: true));
    Check("rage boosts damage", before - b.Health > 24);
}
{
    var w = new World(); var a = new Arthur("a", 1, new(100, 100)); var b = new Fog("b", 2, new(500, 100)); w.Add(a); w.Add(b);
    Tick(w, a, new(Vector2.Zero, b.Position, Ability: true));
    Check("early rewind rejected without cooldown", a.Cooldown(AbilitySlot.Ability) == 0);
    Tick(w, a, new(Vector2.Zero, new(900, 100), Secondary: true));
    Check("blink range bounded", Math.Abs(a.Position.X - 320) < 0.01f);
    a.Health = 70;
    for (int i = 0; i < 195; i++) Tick(w, a, new(Vector2.UnitY, a.Position + Vector2.UnitX));
    Vector2 before = a.Position; a.Health = 20;
    Tick(w, a, new(Vector2.Zero, b.Position, Ability: true));
    Check("rewind restores old position and hp", a.Position.Y < before.Y - 100 && a.Health == 70);
    b.Position = a.Position + new Vector2(50, 0);
    Tick(w, b, new(Vector2.Zero, a.Position, Primary: true));
    Tick(w, a, new(Vector2.Zero, b.Position, Ultimate: true));
    Check("summon friendly fog", w.Fighters.Any(x => x != a && x.Team == a.Team && x.CharacterId == "fog"));
    Wait(w, 485);
    Check("summon expires", !w.Fighters.Any(x => x != a && x.Team == a.Team));
}
{
    var w = new World(); var spider = new Spider("spider", 1, new(100, 100)); var target = new Arthur("target", 2, new(190, 100)); w.Add(spider); w.Add(target);
    Tick(w, spider, new(Vector2.Zero, target.Position, Secondary: true)); Wait(w, 15);
    Check("web damage and 2s root", target.Health < target.MaxHealth && target.HasEffect(EffectKind.Root));
    float x = target.Position.X;
    for (int i = 0; i < 30; i++) Tick(w, target, new(Vector2.UnitX, spider.Position));
    Check("root prevents movement", Math.Abs(x - target.Position.X) < 0.01f);
    Tick(w, target, new(Vector2.Zero, new Vector2(800, 100), Secondary: true));
    Check("root prevents blink without consuming cooldown", Math.Abs(x - target.Position.X) < 0.01f && target.Cooldown(AbilitySlot.Secondary) == 0);
    Wait(w, 120); Check("root expires", !target.HasEffect(EffectKind.Root));
    float hp = spider.Health;
    Tick(w, spider, new(Vector2.Zero, target.Position, Ultimate: true));
    Check("spider ult max hp and size", spider.MaxHealth == 225 && spider.Health > hp && spider.Radius > spider.BaseRadius);
    Wait(w, 425); Check("spider ult expires and clamps hp", spider.MaxHealth == 150 && spider.Health <= 150 && spider.Radius == spider.BaseRadius);
}
{
    var w = new World(); var m = new Mytya("m", 1, new(100, 100)); var a = new Arthur("a", 2, new(160, 100)); w.Add(m); w.Add(a);
    m.Health = 60; m.AddEffect(EffectKind.Stun, 2); m.AddEffect(EffectKind.Root, 2); m.AddEffect(EffectKind.Slow, 2);
    Tick(w, m, new(Vector2.Zero, a.Position, Ability: true));
    Check("cleanse usable during stun", !m.HasEffect(EffectKind.Stun) && !m.HasEffect(EffectKind.Root) && !m.HasEffect(EffectKind.Slow) && m.Health == 90);
    Tick(w, m, new(Vector2.Zero, a.Position, Secondary: true));
    Wait(w, 2);
    Check("basin dash stuns", a.HasEffect(EffectKind.Stun) && a.Health < a.MaxHealth);
}
{
    var w = new World(); var fog = new Fog("fog", 1, new(100, 100)); var target = new Mytya("mask", 2, new(180, 100)); w.Add(fog); w.Add(target);
    Tick(w, fog, new(Vector2.Zero, target.Position, Secondary: true));
    Check("mimic appearance, name and size", fog.DisplayName == "mask" && fog.DisplayCharacterId == "mytya" && fog.Radius == target.Radius);
    Tick(w, fog, new(Vector2.Zero, target.Position, Primary: true));
    Check("mimic breaks on attack", !fog.IsMimicking && fog.DisplayName == "fog" && fog.Radius == fog.BaseRadius);
    Tick(w, fog, new(Vector2.Zero, target.Position, Ability: true));
    Check("fog blinds and slows", target.HasEffect(EffectKind.Blind) && target.HasEffect(EffectKind.Slow));
    Tick(w, fog, new(Vector2.Zero, target.Position, Ultimate: true));
    Check("fog ult buffs", fog.DamageMultiplier > 1 && fog.SpeedMultiplier > 1);
    Wait(w, 365);
    Check("fog ult expires", fog.DamageMultiplier == 1 && fog.SpeedMultiplier == 1);
}
Check("swept hitbox", Math2D.SegmentHitsCircle(new(0, 0), new(100, 0), new(50, 0), 4));
Check("swept miss", !Math2D.SegmentHitsCircle(new(0, 0), new(100, 0), new(50, 10), 4));

if (failures != 0) return 1;
Console.WriteLine("All combat tests passed.");
return 0;
