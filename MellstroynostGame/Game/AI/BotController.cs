using System.Numerics;

namespace MellstroynostGame.Game.AI;

/// <summary>Decisions run only in the authoritative world, using the same commands as human players.</summary>
public sealed class BotController
{
    public FighterInput Decide(World world, Fighter bot, Fighter? preferred = null)
    {
        var target = preferred is { IsAlive: true } && preferred.Team != bot.Team ? preferred :
            world.EnemiesOf(bot).OrderBy(e => Vector2.DistanceSquared(bot.Position, e.Position)).FirstOrDefault();
        if (target == null) return new FighterInput(Vector2.Zero, bot.Position + bot.Facing);
        float distance = Vector2.Distance(bot.Position, target.Position);
        bool visible = world.HasLineOfSight(bot.Position, target.Position);
        Vector2 move = distance > 65 ? world.Navigate(bot, target) : Vector2.Zero;
        return new FighterInput(move, target.Position, Primary: distance < 250 && visible,
            Secondary: distance < 160 && visible, Ability: distance < 160 && visible, Ultimate: distance < 170 && visible);
    }
}
