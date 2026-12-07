using System.Numerics;

namespace MellstroynostGame.Game.Maps;

/// <summary>Per-match hazard state. Definitions are shared; cooldowns are never shared between matches.</summary>
public sealed class ArenaRuntime(ArenaDefinition definition)
{
    private readonly Dictionary<int, float> _pickupReadyAt = new();
    public ArenaDefinition Definition { get; } = definition;
    public void ApplyPickupState(bool[] availability, float time)
    {
        for (int i = 0; i < Math.Min(availability.Length, Definition.Hazards.Count); i++)
            if (availability[i]) _pickupReadyAt.Remove(i); else _pickupReadyAt[i] = time + 1;
    }
    public bool IsPickupAvailable(int index, float time) => !_pickupReadyAt.TryGetValue(index, out float ready) || time >= ready;
    public static bool IsActive(ArenaHazard hazard, float time)
    {
        float phase = (time + hazard.Phase) % 6f;
        return hazard.Kind switch
        {
            HazardKind.Steam or HazardKind.Shadow or HazardKind.Mirror or HazardKind.Gust => phase >= 3 && phase < 5,
            HazardKind.Spikes or HazardKind.Mania or HazardKind.Neon or HazardKind.Dance => phase >= 2 && phase < 4,
            HazardKind.FallingObject => phase >= 3 && phase < 3.6f,
            _ => true
        };
    }
    public static bool IsWarning(ArenaHazard hazard, float time) => hazard.Kind == HazardKind.FallingObject && (time + hazard.Phase) % 6f is >= 2 and < 3;

    public void Update(World world, float dt)
    {
        for (int i = 0; i < Definition.Hazards.Count; i++)
        {
            var zone = Definition.Hazards[i];
            foreach (var fighter in world.Fighters)
            {
                if (!fighter.IsAlive) continue;
                bool inside = zone.Kind == HazardKind.EdgeFog
                    ? fighter.Position.X < zone.Radius || fighter.Position.Y < zone.Radius ||
                      fighter.Position.X > Definition.Width - zone.Radius || fighter.Position.Y > Definition.Height - zone.Radius
                    : Vector2.DistanceSquared(fighter.Position, zone.Center) <= MathF.Pow(zone.Radius + fighter.Radius, 2);
                if (!inside) continue;
                switch (zone.Kind)
                {
                    case HazardKind.Money when IsPickupAvailable(i, world.Time):
                        fighter.AddEffect(EffectKind.SpeedBoost, 3, 1.45f); _pickupReadyAt[i] = world.Time + 8; break;
                    case HazardKind.Heal when IsPickupAvailable(i, world.Time) && fighter.Health < fighter.MaxHealth:
                        fighter.Heal(35); _pickupReadyAt[i] = world.Time + 10; break;
                    case HazardKind.BarbedWire: Damage(world, fighter, 13 * dt, "Проволока"); break;
                    case HazardKind.HotPlate: Damage(world, fighter, 15 * dt, "Плита"); break;
                    case HazardKind.Claws: Damage(world, fighter, 11 * dt, "Когтеточка"); break;
                    case HazardKind.Fence: Damage(world, fighter, 10 * dt, "Забор"); break;
                    case HazardKind.Web when fighter.CharacterId != "spider": fighter.AddEffect(EffectKind.Slow, .2f); break;
                    case HazardKind.Soap or HazardKind.Ice: fighter.AddEffect(EffectKind.Slippery, .3f); break;
                    case HazardKind.EdgeFog: fighter.AddEffect(EffectKind.Blind, .2f); break;
                    case HazardKind.Neon when IsActive(zone, world.Time): fighter.AddEffect(EffectKind.SpeedBoost, .3f, 1.35f); break;
                    case HazardKind.Asphalt: fighter.AddEffect(EffectKind.SpeedBoost, .3f, 1.2f); break;
                    case HazardKind.Steam or HazardKind.Shadow or HazardKind.Mirror when IsActive(zone, world.Time):
                        fighter.AddEffect(EffectKind.Blind, .3f); break;
                    case HazardKind.Spikes when IsActive(zone, world.Time): Damage(world, fighter, 32 * dt, "Шипы"); break;
                    case HazardKind.Mania when IsActive(zone, world.Time):
                        Damage(world, fighter, 18 * dt, "Тьма"); fighter.AddEffect(EffectKind.Blind, .3f); break;
                    case HazardKind.HighGround: fighter.AddEffect(EffectKind.DamageBoost, .3f, 1.3f); break;
                    case HazardKind.Vortex:
                        Vector2 delta = zone.Center - fighter.Position;
                        if (!fighter.HasEffect(EffectKind.Root) && !fighter.HasEffect(EffectKind.Stun))
                            fighter.Position = world.Move(fighter.Position, Math2D.NormalizeOrZero(delta) * 100 * dt, fighter.Radius);
                        if (delta.LengthSquared() < 45 * 45) Damage(world, fighter, 20 * dt, "Воронка");
                        break;
                    case HazardKind.FallingObject when IsActive(zone, world.Time): Damage(world, fighter, 65 * dt, "Падающий объект"); break;
                    case HazardKind.Gust when IsActive(zone, world.Time):
                        if (!fighter.HasEffect(EffectKind.Root) && !fighter.HasEffect(EffectKind.Stun))
                            fighter.Position = world.Move(fighter.Position, Math2D.NormalizeOrZero(fighter.Position - zone.Center) * 160 * dt, fighter.Radius);
                        break;
                    case HazardKind.Shift:
                        if ((world.Time + zone.Phase) % 6 < 3) fighter.AddEffect(EffectKind.SpeedBoost, .3f, 1.3f);
                        else fighter.AddEffect(EffectKind.Slow, .3f);
                        break;
                    case HazardKind.Dance when IsActive(zone, world.Time):
                        fighter.AddEffect(EffectKind.SpeedBoost, .3f, 1.25f); fighter.AddEffect(EffectKind.DamageBoost, .3f, 1.25f); break;
                }
            }
        }
    }
    private static void Damage(World world, Fighter target, float amount, string source) => target.TakeEnvironmentDamage(world, amount, source);
}
