using System.Numerics;
using Canyon;
using MellstroynostGame.Game;
using MellstroynostGame.Game.Characters;

int failures = 0;
void Check(string name, bool ok) { if (!ok) { failures++; Console.Error.WriteLine("FAIL: " + name); } }
var heroes = new TeamHeroConfig(); var settings = new TeamBotConfig(); settings.Validate();
{
    var w = new World(); var bot = new Arthur("bot", 0, new Vector2(200, 350)); var protectedEnemy = new Fog("enemy", 1, new Vector2(230, 350));
    w.Add(bot); w.Add(protectedEnemy); protectedEnemy.AddEffect(EffectKind.SpawnProtection, 2);
    var cmd = TeamBotController.Decide(w, bot, new Vector2(700, 350), 145, true, heroes, settings);
    Check("ignore invulnerable enemy and move toward objective", cmd.Move.X > .9f && !cmd.Primary && !cmd.Secondary && !cmd.Ability && !cmd.Ultimate);
}
{
    var w = new World(); var bot = new Mytya("support", 0, new Vector2(300, 300));
    var protectedEnemy = new Fog("protected", 1, new Vector2(320, 300)); var activeEnemy = new Spider("active", 1, new Vector2(400, 300));
    w.Add(bot); w.Add(protectedEnemy); w.Add(activeEnemy); protectedEnemy.AddEffect(EffectKind.SpawnProtection, 2);
    var cmd = TeamBotController.Decide(w, bot, new Vector2(380, 300), 145, false, heroes, settings);
    Check("support chooses vulnerable enemy", cmd.Aim == activeEnemy.Position && cmd.Primary && !cmd.Ultimate);
    Check("support retreats from nearby threat", cmd.Move.X < -.9f);
    cmd = TeamBotController.Decide(w, bot, new Vector2(380, 300), 145, true, heroes, settings);
    Check("charged ultimate used against nearby target", cmd.Ultimate);
}
{
    var w = new World(); var bot = new Mytya("support", 0, new Vector2(350, 200)); var friend = new Arthur("friend", 0, new Vector2(150, 200));
    w.Add(bot); w.Add(friend); friend.Health = 50;
    var cmd = TeamBotController.Decide(w, bot, new Vector2(350, 350), 145, false, heroes, settings);
    Check("support approaches injured ally near objective", cmd.Move.X < -.9f && !cmd.Ability);
    friend.Position = new Vector2(300, 200);
    cmd = TeamBotController.Decide(w, bot, new Vector2(350, 350), 145, false, heroes, settings);
    Check("support heals nearby ally", cmd.Ability);
}
{
    var w = new World(); var bot = new Arthur("bot", 0, new Vector2(100, 300)); var enemy = new Fog("enemy", 1, new Vector2(250, 300));
    w.Add(bot); w.Add(enemy);
    var cmd = TeamBotController.Decide(w, bot, new Vector2(800, 300), 145, false, heroes, settings);
    Check("does not chase remote enemy away from objective", !cmd.Primary && !cmd.Secondary && cmd.Move.X > .9f && cmd.Aim != enemy.Position);
    enemy.Position = new Vector2(190, 300);
    cmd = TeamBotController.Decide(w, bot, new Vector2(800, 300), 145, false, heroes, settings);
    Check("defends against immediate threat", cmd.Aim == enemy.Position && !cmd.Ultimate);
}
{
    var w = new World(); var bot = new Mytya("shooter", 0, new Vector2(200, 300)); var target = new Fog("target", 1, new Vector2(400, 300));
    w.Add(bot); w.Add(target);
    for (int i = 0; i < 60; i++)
    {
        var cmd = TeamBotController.Decide(w, bot, new Vector2(400, 300), 145, false, heroes, settings);
        w.Update(1f / 60f, new Dictionary<int, FighterInput> { [bot.Id] = cmd });
    }
    Check("bot projectile damages a visible opponent", target.Health < target.MaxHealth);
}
{
    // Exercise a whole local control-point loop with the same fixed-step inputs as the adapter.
    var w = new World(); var blue = new Arthur("blue", 0, new Vector2(200, 350));
    var farRed = new Fog("red", 1, new Vector2(1100, 650)); w.Add(blue); w.Add(farRed);
    blue.AddEffect(EffectKind.SpawnProtection, .5f);
    var objective = new Vector2(650, 350);
    var rules = new ControlPoint(new ControlPointConfig { radius = 145, captureSeconds = 3, scoreToWin = 100 });
    const float dt = 1f / 30f;
    for (int i = 0; i < 360; i++)
    {
        var cmd = TeamBotController.Decide(w, blue, objective, 145, false, heroes, settings);
        TeamHeroRules.ApplySpawnInput(blue, cmd);
        w.Update(dt, new Dictionary<int, FighterInput> { [blue.Id] = cmd });
        int bluePresent = TeamHeroRules.CanContest(blue) && Vector2.DistanceSquared(blue.Position, objective) <= 145 * 145 ? 1 : 0;
        rules.Step(dt, bluePresent, 0);
    }
    Check("bot navigates to and captures objective in a fixed-step match", rules.Owner == 0 && rules.Score(0) > 0);
}
try { new TeamBotConfig { supportRetreatRange = 500 }.Validate(); Check("invalid tuning rejected", false); } catch (ArgumentOutOfRangeException) { }
if (failures > 0) return 1;
Console.WriteLine("Team bot decisions passed."); return 0;
