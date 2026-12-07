using System.Numerics;

namespace MellstroynostGame.Game.Characters;

public sealed class Fog(string name, int team, Vector2 position) : Fighter(name, team, position, 190, 175, 30)
{
    private string? _mimicId;
    private string? _mimicName;
    private float _mimicRadius;
    public bool IsMimicking => _mimicId != null;
    public override string CharacterId => "fog";
    public override string DisplayCharacterId => _mimicId ?? CharacterId;
    public override string DisplayName => _mimicName ?? Name;
    public override float Radius => IsMimicking ? _mimicRadius : base.Radius;
    protected override void BeforeAttack() { _mimicId = null; _mimicName = null; }
    protected override bool UsePrimary(World world, Vector2 aim) { AttackStarted(); world.Melee(this, 38, 40, 32, 120); return true; }
    protected override bool UseSecondary(World world, Vector2 aim)
    {
        var target = world.Fighters.Where(f => f != this && f.IsAlive).OrderBy(f => Vector2.DistanceSquared(f.Position, Position)).FirstOrDefault();
        if (target == null) return false;
        _mimicId = target.DisplayCharacterId; _mimicName = target.DisplayName; _mimicRadius = target.DisplayRadius; return true;
    }
    protected override bool UseAbility(World world, Vector2 aim)
    {
        AttackStarted(); world.Area(this, 135, 8, effect: EffectKind.Slow, duration: 3);
        foreach (var e in world.EnemiesOf(this).Where(e => Vector2.Distance(e.Position, Position) <= 135 + e.Radius && world.HasLineOfSight(Position, e.Position))) e.AddEffect(EffectKind.Blind, 2);
        return true;
    }
    protected override bool UseUltimate(World world, Vector2 aim)
    {
        AddEffect(EffectKind.SpeedBoost, 6, 1.65f); AddEffect(EffectKind.DamageBoost, 6, 1.65f); return true;
    }
    protected override float BaseCooldown(AbilitySlot slot) => slot switch
    { AbilitySlot.Primary => 1.0f, AbilitySlot.Secondary => 7, AbilitySlot.Ability => 8, _ => 22 };
}
