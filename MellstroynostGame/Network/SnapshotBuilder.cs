using MellstroynostGame.Game;
using MellstroynostGame.Game.Characters;

namespace MellstroynostGame.Network;

public static class SnapshotBuilder
{
    public static MatchSnapshot Create(World world, long sequence, LobbyPlayer[] scores, int round = 1, bool finished = false, int winnerTeam = -1) => new(sequence, world.Time,
        world.Fighters.Select(f => new FighterState(f.Id, f.Position, f.Facing, f.DisplayCharacterId, f.DisplayName,
            f.DisplayRadius, f.Health, f.MaxHealth, f.HasEffect(EffectKind.Blind), f.Cooldown(AbilitySlot.Primary),
            f.Cooldown(AbilitySlot.Secondary), f.Cooldown(AbilitySlot.Ability), f.Cooldown(AbilitySlot.Ultimate), f.IsAlive, f.Team, f.Effects.Select(e => e.Kind).ToArray(),
            f is Arthur arthur ? arthur.Rage : 0,
            Enum.GetValues<AbilitySlot>().Select(f.CooldownMaximum).ToArray())).ToArray(),
        world.Projectiles.Select(p => new ProjectileState(p.Id, p.Position, p.Radius, p.Owner.CharacterId)).ToArray(),
        world.Pulses.Select(p => new PulseState(p.Position, p.Radius, p.Area)).ToArray(),
        world.Arena?.Hazards.Select((_, i) => world.MapRuntime!.IsPickupAvailable(i, world.Time)).ToArray() ?? [], scores, round, finished, winnerTeam);
}
