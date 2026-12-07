using System;
using System.Linq;
using System.Numerics;
using MellstroynostGame.Game;

namespace Canyon
{
    public enum HeroRole { Tank, Damage, Support }

    /// <summary>Provisional team-mode tuning, editable on the scene bootstrap.</summary>
    [Serializable]
    public sealed class TeamHeroConfig
    {
        public float ultimatePassivePerSecond = 1.25f;
        public float ultimatePerDamage = .12f;
        public float ultimatePerHealing = .15f;
        public float supportHeal = 35f;
        public float supportRange = 170f;
        public void Validate()
        {
            if (!Valid(ultimatePassivePerSecond) || !Valid(ultimatePerDamage) || !Valid(ultimatePerHealing) ||
                !Valid(supportHeal) || !Valid(supportRange) || supportRange == 0)
                throw new ArgumentOutOfRangeException("Team hero settings must be finite and nonnegative; support range must be positive.");
        }
        static bool Valid(float v) => !float.IsNaN(v) && !float.IsInfinity(v) && v >= 0;
    }

    public static class TeamHeroRules
    {
        // Roles describe the existing kits; they do not silently alter legacy HP or damage.
        public static HeroRole Role(string id)
        {
            switch (id)
            {
                case "fog": return HeroRole.Tank;
                case "mytya": return HeroRole.Support;
                default: return HeroRole.Damage;
            }
        }
        public static string RoleName(HeroRole role)
        {
            switch (role) { case HeroRole.Tank: return "ТАНК"; case HeroRole.Support: return "ПОДДЕРЖКА"; default: return "УРОН"; }
        }
        public static FighterInput GateUltimate(FighterInput input, UltimateMeter meter)
        {
            return new FighterInput(input.Move, input.Aim, input.Primary, input.Secondary, input.Ability,
                input.Ultimate && meter != null && meter.Ready, input.Taunt);
        }
        /// <summary>Returns effective healing only; no charge for overheal, enemies, summons or blocked allies.</summary>
        public static float HealAllies(World world, Fighter healer, TeamHeroConfig config)
        {
            float healed = 0;
            foreach (var ally in world.Fighters.Where(f => f != healer && f.OwnerId == 0 && f.Team == healer.Team && f.IsAlive))
            {
                if (Vector2.DistanceSquared(healer.Position, ally.Position) > config.supportRange * config.supportRange || !world.HasLineOfSight(healer.Position, ally.Position)) continue;
                float before = ally.Health;
                ally.Heal(config.supportHeal);
                healed += ally.Health - before;
            }
            return healed;
        }
    }

    /// <summary>Charge is owned by a team slot and survives respawn; only a successful ultimate spends it.</summary>
    public sealed class UltimateMeter
    {
        public const float Maximum = 100f;
        public float Charge { get; private set; }
        public bool Ready => Charge >= Maximum;
        public void Add(float amount)
        {
            if (amount > 0 && !float.IsNaN(amount) && !float.IsInfinity(amount)) Charge = Math.Min(Maximum, Charge + amount);
        }
        public bool Spend()
        {
            if (!Ready) return false;
            Charge = 0; return true;
        }
    }
}
