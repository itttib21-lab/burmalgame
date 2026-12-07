using System;
using System.Linq;
using System.Numerics;
using MellstroynostGame.Game;

namespace Canyon
{
    /// <summary>Provisional tactical settings in simulation units. Actual weapons retain their existing balance.</summary>
    [Serializable]
    public sealed class TeamBotConfig
    {
        public float engagementRange = 280f;
        public float emergencyRange = 110f;
        public float objectiveLeash = 2.3f;
        public float supportRetreatRange = 110f;
        public float supportPreferredRange = 220f;
        public float supportFollowRange = 350f;
        public void Validate()
        {
            if (!Positive(engagementRange) || !Positive(emergencyRange) || !Positive(objectiveLeash) ||
                !Positive(supportRetreatRange) || !Positive(supportPreferredRange) || !Positive(supportFollowRange) ||
                emergencyRange > engagementRange || supportRetreatRange >= supportPreferredRange)
                throw new ArgumentOutOfRangeException("Invalid team bot distances.");
        }
        static bool Positive(float x) => x > 0 && !float.IsNaN(x) && !float.IsInfinity(x);
    }

    /// <summary>Local team bots use the same input and wall collision rules as players.</summary>
    public static class TeamBotController
    {
        public static FighterInput Decide(World world, Fighter bot, Vector2 objective, float objectiveRadius,
            bool ultimateReady, TeamHeroConfig heroes, TeamBotConfig config)
        {
            if (!bot.IsAlive) return new FighterInput(Vector2.Zero, bot.Position + bot.Facing);
            var target = world.EnemiesOf(bot)
                .Where(f => !f.HasEffect(EffectKind.SpawnProtection) &&
                    Vector2.DistanceSquared(f.Position, bot.Position) <= config.engagementRange * config.engagementRange &&
                    world.HasLineOfSight(bot.Position, f.Position) &&
                    (Vector2.DistanceSquared(f.Position, objective) <= objectiveRadius * objectiveRadius * config.objectiveLeash * config.objectiveLeash ||
                     Vector2.DistanceSquared(f.Position, bot.Position) <= config.emergencyRange * config.emergencyRange))
                .OrderBy(f => Vector2.DistanceSquared(f.Position, bot.Position)).ThenBy(f => f.Id).FirstOrDefault();
            bool isSupport = bot.CharacterId == "mytya";
            bool heal = isSupport && TeamHeroRules.SupportShouldUseAbility(world, bot, heroes);
            if (target == null)
            {
                // Follow a nearby injured teammate only if they are still near the objective.
                var injured = isSupport ? world.Fighters.Where(f => f != bot && f.IsAlive && f.OwnerId == 0 && f.Team == bot.Team &&
                        f.MaxHealth - f.Health >= heroes.supportBotMinMissingHealth && f.Health < f.MaxHealth &&
                        Vector2.DistanceSquared(f.Position, bot.Position) <= config.supportFollowRange * config.supportFollowRange &&
                        Vector2.DistanceSquared(f.Position, objective) <= objectiveRadius * objectiveRadius * config.objectiveLeash * config.objectiveLeash)
                    .OrderBy(f => f.Health / f.MaxHealth).ThenBy(f => f.Id).FirstOrDefault() : null;
                Vector2 destination = injured != null && !heal ? injured.Position : objective;
                float stopDistance = injured != null && !heal ? (world.HasLineOfSight(bot.Position, injured.Position) ? heroes.supportRange * .7f : 0f) : objectiveRadius * .6f;
                Vector2 move = Vector2.DistanceSquared(bot.Position, destination) > stopDistance * stopDistance
                    ? world.Navigate(bot, destination) : Vector2.Zero;
                return new FighterInput(move, bot.Position + bot.Facing, Ability: heal);
            }
            float distance = Vector2.Distance(bot.Position, target.Position);
            Vector2 movement;
            if (isSupport && distance < config.supportRetreatRange)
            {
                Vector2 away = Math2D.NormalizeOrZero(bot.Position - target.Position);
                if (away == Vector2.Zero) away = -bot.Facing;
                Vector2 retreat = world.FindFreePosition(bot.Position + away * 120f, bot.Radius);
                // Do not retreat so far that the bot abandons a nearby objective.
                movement = Vector2.DistanceSquared(retreat, objective) <= objectiveRadius * objectiveRadius * config.objectiveLeash * config.objectiveLeash
                    ? world.Navigate(bot, retreat) : Vector2.Zero;
            }
            else
            {
                float desired = isSupport ? config.supportPreferredRange : 65f;
                movement = distance > desired ? world.Navigate(bot, target.Position) : Vector2.Zero;
            }
            float meleeReach = bot.CharacterId == "fog" ? 78f : bot.CharacterId == "spider" ? 57f : 60f;
            bool meleeRange = distance <= meleeReach + target.Radius;
            bool primary = isSupport ? distance <= 275f : meleeRange;
            bool secondary = bot.CharacterId == "spider" ? distance <= 260f :
                (bot.CharacterId == "arthur" || bot.CharacterId == "herman") && distance > 100f && distance <= 220f;
            bool ability = isSupport ? heal : bot.CharacterId == "fog" ? distance <= 135f + target.Radius :
                bot.CharacterId == "spider" ? distance > 80f && distance <= 185f : bot.Health < bot.MaxHealth * .5f && world.Time >= 3.1f;
            bool ultimate = ultimateReady && bot.Cooldown(AbilitySlot.Ultimate) <= 0 && distance <= 165f + target.Radius;
            return new FighterInput(movement, target.Position, primary, secondary, ability, ultimate);
        }
    }
}
