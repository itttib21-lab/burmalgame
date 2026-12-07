using System;
using System.Linq;
using System.Collections.Generic;
using System.Numerics;
using MellstroynostGame.Game;

namespace Canyon
{
    public enum HeroRole { Tank, Damage, Support }

    /// <summary>Provisional team-mode tuning, editable on the scene bootstrap.</summary>
    [Serializable]
    public sealed class TeamHeroConfig
    {
        public float spawnProtectionSeconds = 2.5f;
        public float assistWindowSeconds = 8f;
        public float ultimatePassivePerSecond = 1.25f;
        public float ultimatePerDamage = .12f;
        public float ultimatePerHealing = .15f;
        public float supportHeal = 35f;
        public float supportRange = 170f;
        public float supportBotMinMissingHealth = 10f;
        public float tankShield = 45f;
        public float tankShieldRange = 150f;
        public float tankShieldSeconds = 4f;
        public float shieldedHealMultiplier = 1.3f;
        public void Validate()
        {
            if (!Valid(spawnProtectionSeconds) || !Valid(assistWindowSeconds) || assistWindowSeconds == 0 || !Valid(ultimatePassivePerSecond) || !Valid(ultimatePerDamage) || !Valid(ultimatePerHealing) ||
                !Valid(supportHeal) || !Valid(supportBotMinMissingHealth) || !Valid(supportRange) || supportRange == 0 ||
                !Valid(tankShield) || !Valid(tankShieldRange) || tankShieldRange == 0 ||
                !Valid(tankShieldSeconds) || tankShieldSeconds == 0 || !Valid(shieldedHealMultiplier) || shieldedHealMultiplier < 1)
                throw new ArgumentOutOfRangeException("Invalid team hero settings: check finite nonnegative values, positive ranges and duration, and heal multiplier >= 1.");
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
        public static string RoleShort(HeroRole role)
        {
            switch (role) { case HeroRole.Tank: return "Т"; case HeroRole.Support: return "П"; default: return "У"; }
        }
        public static FighterInput GateUltimate(FighterInput input, UltimateMeter meter)
        {
            return new FighterInput(input.Move, input.Aim, input.Primary, input.Secondary, input.Ability,
                input.Ultimate && meter != null && meter.Ready, input.Taunt);
        }
        /// <summary>Any attack/ability attempt cancels spawn protection, even if on cooldown.</summary>
        public static void ApplySpawnInput(Fighter fighter, FighterInput input)
        {
            if (input.Primary || input.Secondary || input.Ability || input.Ultimate)
                fighter.RemoveEffect(EffectKind.SpawnProtection);
        }
        public static bool CanContest(Fighter fighter) => fighter.IsAlive && !fighter.HasEffect(EffectKind.SpawnProtection);
        /// <summary>Save healing for meaningful missing health or a self-cleanse.</summary>
        public static bool SupportShouldUseAbility(World world, Fighter healer, TeamHeroConfig config)
        {
            if (healer.CharacterId != "mytya" || !healer.IsAlive) return false;
            if ((healer.Health < healer.MaxHealth && healer.MaxHealth - healer.Health >= config.supportBotMinMissingHealth) ||
                healer.HasEffect(EffectKind.Stun) || healer.HasEffect(EffectKind.Root) ||
                healer.HasEffect(EffectKind.Slow) || healer.HasEffect(EffectKind.Blind) || healer.HasEffect(EffectKind.Slippery)) return true;
            return world.Fighters.Any(f => f != healer && f.OwnerId == 0 && f.Team == healer.Team && f.IsAlive &&
                f.MaxHealth - f.Health >= config.supportBotMinMissingHealth && f.Health < f.MaxHealth &&
                Vector2.DistanceSquared(f.Position, healer.Position) <= config.supportRange * config.supportRange && world.HasLineOfSight(f.Position, healer.Position));
        }
        /// <summary>Fog shields living teammates in sight, including himself; summoned units are excluded.</summary>
        public static int ShieldAllies(World world, Fighter tank, TeamHeroConfig config)
        {
            if (!tank.IsAlive) return 0;
            int count = 0;
            foreach (var ally in world.Fighters.Where(f => f.OwnerId == 0 && f.Team == tank.Team && f.IsAlive))
            {
                if (Vector2.DistanceSquared(tank.Position, ally.Position) > config.tankShieldRange * config.tankShieldRange || !world.HasLineOfSight(tank.Position, ally.Position)) continue;
                ally.GrantShield(config.tankShield, config.tankShieldSeconds); count++;
            }
            return count;
        }
        /// <summary>Returns effective healing only; no charge for overheal, enemies, summons or blocked allies.</summary>
        public static float HealAllies(World world, Fighter healer, TeamHeroConfig config)
        {
            if (!healer.IsAlive) return 0;
            float healed = 0;
            foreach (var ally in world.Fighters.Where(f => f != healer && f.OwnerId == 0 && f.Team == healer.Team && f.IsAlive))
            {
                if (Vector2.DistanceSquared(healer.Position, ally.Position) > config.supportRange * config.supportRange || !world.HasLineOfSight(healer.Position, ally.Position)) continue;
                float before = ally.Health;
                ally.Heal(config.supportHeal * (ally.Shield > 0 ? config.shieldedHealMultiplier : 1f));
                healed += ally.Health - before;
            }
            return healed;
        }
    }

    /// <summary>Tracks recent effective damage by stable roster slot, including across attacker respawns.</summary>
    public sealed class AssistTracker
    {
        readonly float window;
        readonly Dictionary<int, Dictionary<int, float>> hits = new Dictionary<int, Dictionary<int, float>>();
        public AssistTracker(float windowSeconds)
        {
            if (windowSeconds <= 0 || float.IsNaN(windowSeconds) || float.IsInfinity(windowSeconds)) throw new ArgumentOutOfRangeException(nameof(windowSeconds));
            window = windowSeconds;
        }
        public void Record(int victim, int attacker, float time)
        {
            if (victim == attacker || float.IsNaN(time) || float.IsInfinity(time)) return;
            if (!hits.TryGetValue(victim, out var entries)) { entries = new Dictionary<int, float>(); hits.Add(victim, entries); }
            entries[attacker] = time;
        }
        public int[] Resolve(int victim, int killer, float time)
        {
            if (!hits.TryGetValue(victim, out var entries)) return Array.Empty<int>();
            hits.Remove(victim);
            return entries.Where(e => e.Key != killer && e.Value <= time && time - e.Value <= window).Select(e => e.Key).OrderBy(x => x).ToArray();
        }
        public void Discard(int victim) => hits.Remove(victim);
        public void Prune(float time)
        {
            foreach (var victim in hits.Keys.ToArray())
            {
                var entries = hits[victim];
                foreach (var attacker in entries.Where(e => time - e.Value > window).Select(e => e.Key).ToArray()) entries.Remove(attacker);
                if (entries.Count == 0) hits.Remove(victim);
            }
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
