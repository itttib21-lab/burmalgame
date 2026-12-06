using System.Numerics;

namespace MellstroynostGame.Game.Characters;

// The separate boss mode is intentionally not implemented; the registry can add it later.
public sealed class Spider(string name, int team, Vector2 position) : Fighter(name, team, position, 150, 205, 25)
{
    protected override bool RequiresMovement(AbilitySlot slot) => slot == AbilitySlot.Ability;
    public override string CharacterId => "spider";
    protected override bool UsePrimary(World world, Vector2 aim) { AttackStarted(); world.Melee(this, 27, 30, 17, 40); return true; }
    protected override bool UseSecondary(World world, Vector2 aim) { AttackStarted(); world.Shoot(this, 500, 7, 8, 1.1f, effect: EffectKind.Root, duration: 2); return true; }
    protected override bool UseAbility(World world, Vector2 aim) { AttackStarted(); Dash(Facing, 650, 0.25f, 20, 0.25f); return true; }
    protected override bool UseUltimate(World world, Vector2 aim)
    {
        bool alreadyLarge = HasEffect(EffectKind.SizeBoost);
        AddEffect(EffectKind.SizeBoost, 7); AddEffect(EffectKind.AttackSpeedBoost, 7, 1.6f);
        if (!alreadyLarge) Heal(BaseMaxHealth * 0.5f);
        return true;
    }
    protected override float BaseCooldown(AbilitySlot slot) => slot switch
    { AbilitySlot.Primary => 0.42f, AbilitySlot.Secondary => 5, AbilitySlot.Ability => 5, _ => 22 };
}
