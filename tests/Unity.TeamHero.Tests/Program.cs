using System.Numerics;
using Canyon;
using MellstroynostGame.Game;
using MellstroynostGame.Game.Characters;
using MellstroynostGame.Game.Maps;

int failures = 0;
void Check(string name, bool ok) { if (!ok) { Console.Error.WriteLine("FAIL: " + name); failures++; } }
Check("roles", TeamHeroRules.Role("fog") == HeroRole.Tank && TeamHeroRules.Role("mytya") == HeroRole.Support && TeamHeroRules.Role("spider") == HeroRole.Damage);
var meter = new UltimateMeter();
var input = new FighterInput(Vector2.UnitX, Vector2.One, true, true, true, true, true);
var gated = TeamHeroRules.GateUltimate(input, meter);
Check("only ultimate blocked", !gated.Ultimate && gated.Primary && gated.Secondary && gated.Ability && gated.Taunt && gated.Move == input.Move);
Check("cannot spend early", !meter.Spend());
meter.Add(35); meter.Add(float.NaN); meter.Add(-1); meter.Add(65);
Check("meter clamps and rejects invalid", meter.Ready && meter.Charge == 100);
Check("gate opens on full charge", TeamHeroRules.GateUltimate(input, meter).Ultimate);
Check("spend once", meter.Spend() && !meter.Spend() && meter.Charge == 0);
var config = new TeamHeroConfig { supportHeal = 35, supportRange = 170 }; config.Validate();
var world = new World();
var healer = new Mytya("medic", 0, new Vector2(100, 100));
var ally = new Arthur("ally", 0, new Vector2(150, 100));
var distant = new Arthur("far", 0, new Vector2(500, 100));
var enemy = new Fog("enemy", 1, new Vector2(150, 150));
world.Add(healer); world.Add(ally); world.Add(distant); world.Add(enemy);
ally.Health = 110; distant.Health = 50; enemy.Health = 50;
float amount = TeamHeroRules.HealAllies(world, healer, config);
Check("heals only actual missing ally hp", amount == 15 && ally.Health == ally.MaxHealth && distant.Health == 50 && enemy.Health == 50);
Check("overheal earns nothing", TeamHeroRules.HealAllies(world, healer, config) == 0);
Fighter? actualAttacker = null; Fighter? actualVictim = null; float actualDamage = 0;
world.DamageDealt += (a, v, damage) => { actualAttacker = a; actualVictim = v; actualDamage += damage; };
world.Melee(ally, 28, 80, 500);
Check("damage event reports actual lethal damage and no allies", actualAttacker == ally && actualVictim == enemy && actualDamage == 50);
config.supportRange = 0;
try { config.Validate(); Check("invalid config rejected", false); } catch (ArgumentOutOfRangeException) { }
var palette = new ArenaPalette(new Rgb(), new Rgb(), new Rgb(), new Rgb());
var arena = new ArenaBuilder("walls", "Walls", ArenaSeason.Year2025, palette, "test", 1000, 700).Wall(.2f, 0f, .02f, .5f).Build();
var blockedWorld = new World(arena); var medic = new Mytya("medic", 0, new Vector2(150, 100)); var blockedAlly = new Arthur("blocked", 0, new Vector2(250, 100));
blockedWorld.Add(medic); blockedWorld.Add(blockedAlly); blockedAlly.Health = 50;
Check("healing cannot pass walls", TeamHeroRules.HealAllies(blockedWorld, medic, new TeamHeroConfig()) == 0 && blockedAlly.Health == 50);
{
    var w = new World();
    var tank = new Fog("tank", 0, new Vector2(100, 100));
    var support = new Mytya("support", 0, new Vector2(110, 100));
    var friend = new Arthur("friend", 0, new Vector2(150, 100));
    var foe = new Spider("foe", 1, new Vector2(160, 140));
    w.Add(tank); w.Add(support); w.Add(friend); w.Add(foe);
    var cfg = new TeamHeroConfig();
    Check("support bot saves E when no healing is needed", !TeamHeroRules.SupportShouldUseAbility(w, support, cfg));
    friend.Health = 50;
    Check("support bot heals an injured ally", TeamHeroRules.SupportShouldUseAbility(w, support, cfg));
    Check("shield affects self and allies only", TeamHeroRules.ShieldAllies(w, tank, cfg) == 3 && tank.Shield == 45 && friend.Shield == 45 && foe.Shield == 0);
    TeamHeroRules.ShieldAllies(w, tank, cfg);
    Check("shield grants do not stack", friend.Shield == 45);
    float healing = TeamHeroRules.HealAllies(w, support, cfg);
    Check("shield and healing synergy", Math.Abs(healing - 45.5f) < .001f && Math.Abs(friend.Health - 95.5f) < .001f);
    float reported = 0;
    w.DamageDealt += (a, v, damage) => { if (v == friend) reported += damage; };
    friend.TakeDamage(w, foe, 60, Vector2.Zero);
    Check("shield absorbs before health and excludes blocked damage from credit", friend.Shield == 0 && Math.Abs(friend.Health - 80.5f) < .001f && Math.Abs(reported - 15) < .001f);
    friend.GrantShield(20, .1f); friend.GrantShield(10, .05f);
    Check("weaker shield does not lower strength or duration", friend.Shield == 20 && Math.Abs(friend.ShieldRemaining - .1f) < .001f);
    w.Update(.1f, new Dictionary<int, FighterInput>());
    Check("shield expires", friend.Shield == 0 && friend.ShieldRemaining == 0);
    friend.GrantShield(20, 2); float before = friend.Health;
    friend.TakeEnvironmentDamage(w, 25, "hazard");
    Check("shield protects against environmental damage", friend.Shield == 0 && Math.Abs(before - friend.Health - 5) < .001f);
    friend.GrantShield(float.NaN, 2); friend.GrantShield(2, float.PositiveInfinity);
    Check("invalid shields rejected", friend.Shield == 0);
}
{
    var w = new World(arena);
    var tank = new Fog("tank", 0, new Vector2(150, 100));
    var wallAlly = new Arthur("ally", 0, new Vector2(250, 100));
    w.Add(tank); w.Add(wallAlly); wallAlly.Health = 50;
    var cfg = new TeamHeroConfig();
    Check("shield cannot pass through wall", TeamHeroRules.ShieldAllies(w, tank, cfg) == 1 && wallAlly.Shield == 0);
    var wallMedic = new Mytya("medic", 0, new Vector2(150, 150)); w.Add(wallMedic);
    Check("support bot does not heal through wall", !TeamHeroRules.SupportShouldUseAbility(w, wallMedic, cfg));
    wallMedic.AddEffect(EffectKind.Stun, 1);
    Check("support bot cleanses stun", TeamHeroRules.SupportShouldUseAbility(w, wallMedic, cfg));
    cfg.tankShieldSeconds = 0;
    try { cfg.Validate(); Check("invalid shield config rejected", false); } catch (ArgumentOutOfRangeException) { }
}
if (failures != 0) return 1;
Console.WriteLine("Team hero rules passed."); return 0;
