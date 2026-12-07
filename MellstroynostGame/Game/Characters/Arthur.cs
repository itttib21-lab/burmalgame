using System.Numerics;

namespace MellstroynostGame.Game.Characters;

public sealed class Arthur(string name, int team, Vector2 position, bool herman = false)
    : Fighter(name, team, position, 125, 220, 20)
{
    private int? _offender;
    public float Rage { get; private set; }
    protected override bool RequiresMovement(AbilitySlot slot) => slot is AbilitySlot.Secondary or AbilitySlot.Ability;
    public override string CharacterId => herman ? "herman" : "arthur";
    protected override void OnAttacked(Fighter attacker) => Provoke(attacker);
    public override void OnTaunted(Fighter offender) { if (offender.Team != Team) Provoke(offender); }
    private void Provoke(Fighter offender)
    {
        _offender = offender.Id;
        Rage = Math.Min(100, Rage + 35);
        AddEffect(EffectKind.DamageBoost, 5, 1f + Rage / 100f);
    }
    protected override void OnTick(World world, float dt) => Rage = Math.Max(0, Rage - 7 * dt);
    protected override bool UsePrimary(World world, Vector2 aim) { AttackStarted(); world.Melee(this, 28, 32, 24, 90); return true; }
    protected override bool UseSecondary(World world, Vector2 aim)
    {
        Position = world.FindFreePosition(Position + Math2D.ClampLength(aim - Position, 220), Radius);
        Velocity = Vector2.Zero; return true;
    }
    protected override bool UseAbility(World world, Vector2 aim) => Rewind(world, 3f);
    protected override bool UseUltimate(World world, Vector2 aim) { world.SummonFog(this, _offender, herman ? 7 : 8); return true; }
    protected override float BaseCooldown(AbilitySlot slot) => slot switch
    {
        AbilitySlot.Primary => herman ? 0.7f : 0.6f, AbilitySlot.Secondary => herman ? 3.2f : 3.5f,
        AbilitySlot.Ability => herman ? 10f : 11f, _ => herman ? 22f : 24f
    };
}
