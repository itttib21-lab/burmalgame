using System.Numerics;

namespace MellstroynostGame.Game;

public enum CharacterStatus { Canon, NonCanon, Unclear }
public enum EffectKind { Stun, Root, Slow, Blind, Slippery, DamageBoost, SpeedBoost, AttackSpeedBoost, SizeBoost, SpawnProtection }
public enum AbilitySlot { Primary, Secondary, Ability, Ultimate }

public readonly record struct FighterInput(Vector2 Move, Vector2 Aim, bool Primary = false,
    bool Secondary = false, bool Ability = false, bool Ultimate = false, bool Taunt = false);

public sealed record CharacterDefinition(string Id, string Name, string City, CharacterStatus Status,
    Func<string, int, Vector2, Fighter> Create)
{
    public string Tag => Status switch
    {
        CharacterStatus.Canon => "(!)", CharacterStatus.NonCanon => "(?)", _ => "(#)"
    };
}

public sealed class StatusEffect(EffectKind kind, float remaining, float magnitude = 1f)
{
    public EffectKind Kind { get; } = kind;
    public float Remaining { get; set; } = remaining;
    public float Magnitude { get; set; } = magnitude;
}

public readonly record struct DamageEvent(int FighterId, Vector2 Position, float Amount, float Time);
public readonly record struct AbilityEvent(int FighterId, AbilitySlot Slot, float Time);
public readonly record struct TauntEvent(int FighterId, Vector2 Position, float Time);

public readonly record struct KillEvent(string Killer, string Victim, int KillerId = 0, int VictimId = 0);

public static class Math2D
{
    public static Vector2 NormalizeOrZero(Vector2 value) => value.LengthSquared() > 0.00001f ? Vector2.Normalize(value) : Vector2.Zero;
    public static Vector2 ClampLength(Vector2 value, float length) => value.LengthSquared() > length * length ? NormalizeOrZero(value) * length : value;
    // Segment-circle collision prevents fast projectiles from tunnelling through a fighter.
    public static bool SegmentHitsCircle(Vector2 from, Vector2 to, Vector2 center, float radius) =>
        SegmentCircleHitTime(from, to, center, radius).HasValue;

    public static float? SegmentCircleHitTime(Vector2 from, Vector2 to, Vector2 center, float radius)
    {
        Vector2 delta = to - from, offset = from - center;
        float c = offset.LengthSquared() - radius * radius;
        if (c <= 0) return 0;
        float a = delta.LengthSquared();
        if (a < 0.00001f) return null;
        float b = Vector2.Dot(offset, delta);
        float discriminant = b * b - a * c;
        if (discriminant < 0) return null;
        float t = (-b - MathF.Sqrt(discriminant)) / a;
        return t >= 0 && t <= 1 ? t : null;
    }
}
