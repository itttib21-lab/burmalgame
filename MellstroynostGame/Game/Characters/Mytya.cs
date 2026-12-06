using System.Numerics;

namespace MellstroynostGame.Game.Characters;

public sealed class Mytya(string name, int team, Vector2 position) : Fighter(name, team, position, 120, 225, 21)
{
    protected override bool RequiresMovement(AbilitySlot slot) => slot == AbilitySlot.Secondary;
    public override string CharacterId => "mytya";
    protected override bool CanUseAbilityWhileStunned => true;
    protected override float Acceleration => 280f; // slow acceleration and deceleration: basin inertia
    protected override bool UsePrimary(World world, Vector2 aim) { AttackStarted(); world.Shoot(this, 450, 8, 14, 0.65f, 150); return true; }
    protected override bool UseSecondary(World world, Vector2 aim) { AttackStarted(); Dash(Facing, 600, 0.32f, 18, 1f); return true; }
    protected override bool UseAbility(World world, Vector2 aim) { Cleanse(); Heal(30); return true; }
    protected override bool UseUltimate(World world, Vector2 aim) { AttackStarted(); world.Area(this, 165, 35, 500); return true; }
    protected override float BaseCooldown(AbilitySlot slot) => slot switch
    { AbilitySlot.Primary => 0.35f, AbilitySlot.Secondary => 5, AbilitySlot.Ability => 9, _ => 20 };
}
