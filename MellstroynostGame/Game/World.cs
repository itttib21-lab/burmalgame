using System.Numerics;
using MellstroynostGame.Game.Characters;
using MellstroynostGame.Game.AI;
using MellstroynostGame.Game.Maps;

namespace MellstroynostGame.Game;

public sealed record CombatPulse(Vector2 Position, float Radius, bool Area, float ExpiresAt);

public sealed class Projectile(Fighter owner, Vector2 position, Vector2 velocity, float radius,
    float damage, float life, float knockback = 0, EffectKind? effect = null, float effectDuration = 0)
{
    public int Id { get; internal set; }
    public Fighter Owner { get; } = owner;
    public Vector2 Position { get; internal set; } = position;
    public Vector2 Velocity { get; } = velocity;
    public float Radius { get; } = radius;
    public float Damage { get; } = damage;
    public float Life { get; internal set; } = life;
    public float Knockback { get; } = knockback;
    public EffectKind? Effect { get; } = effect;
    public float EffectDuration { get; } = effectDuration;
}

/// <summary>Fixed-step authoritative simulation; callers supply validated player inputs.</summary>
public sealed class World(float width = 1200, float height = 700)
{
    private readonly List<Fighter> _fighters = new();
    private readonly BotNavigator _navigator = new();
    private readonly BotController _bots = new();
    private readonly List<Projectile> _projectiles = new();
    private readonly List<CombatPulse> _pulses = new();
    private readonly List<(Fighter Fighter, float Expires, int? Target)> _summons = new();
    private readonly List<Fighter> _pending = new();
    private readonly Dictionary<int, (Vector2 Position, float Amount)> _damage = new();
    private float _damageTimer;
    private int _nextId = 1;
    private int _nextProjectileId = 1;
    public World(ArenaDefinition arena) : this(arena.Width, arena.Height)
    {
        Arena = arena ?? throw new ArgumentNullException(nameof(arena));
        MapRuntime = new ArenaRuntime(arena);
    }
    public ArenaDefinition? Arena { get; }
    public ArenaRuntime? MapRuntime { get; }
    public float Width { get; } = width;
    public float Height { get; } = height;
    public float Time { get; private set; }
    public IReadOnlyList<Fighter> Fighters => _fighters.AsReadOnly();
    public IReadOnlyList<Projectile> Projectiles => _projectiles.AsReadOnly();
    public IReadOnlyList<CombatPulse> Pulses => _pulses.AsReadOnly();
    public event Action<KillEvent>? Killed;
    public event Action<DamageEvent>? Damaged;
    /// <summary>Immediate actual damage, distinct from the aggregated display event.</summary>
    public event Action<Fighter, Fighter, float>? DamageDealt;
    public event Action<AbilityEvent>? AbilityUsed;
    public event Action<TauntEvent>? Taunted;

    public void Add(Fighter fighter)
    {
        ArgumentNullException.ThrowIfNull(fighter);
        if (fighter.Id != 0) throw new InvalidOperationException("A fighter can only be added once.");
        fighter.Id = _nextId++;
        fighter.Position = FindFreePosition(fighter.Position, fighter.Radius);
        _fighters.Add(fighter);
    }
    public Vector2 Clamp(Vector2 p, float radius) => new(Math.Clamp(p.X, radius, Width - radius), Math.Clamp(p.Y, radius, Height - radius));
    public bool IsFree(Vector2 position, float radius) => position.X >= radius && position.Y >= radius &&
        position.X <= Width - radius && position.Y <= Height - radius &&
        (Arena == null || Arena.Walls.All(w => !MapGeometry.CircleIntersectsRect(position, radius, w.Bounds)));

    public Vector2 FindFreePosition(Vector2 desired, float radius)
    {
        Vector2 position = Clamp(desired, radius);
        if (IsFree(position, radius)) return position;
        // Used for spawn, blink, rewind and size changes. Deterministic local search, then a full-grid fallback.
        for (float distance = 10; distance <= 250; distance += 10)
            for (int i = 0; i < 32; i++)
            {
                float angle = i * MathF.Tau / 32;
                Vector2 candidate = Clamp(position + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance, radius);
                if (IsFree(candidate, radius)) return candidate;
            }
        for (float y = radius; y <= Height - radius; y += 10)
            for (float x = radius; x <= Width - radius; x += 10)
                if (IsFree(new Vector2(x, y), radius)) return new Vector2(x, y);
        throw new InvalidOperationException("Arena has no free position for this fighter.");
    }
    public Vector2 Move(Vector2 position, Vector2 displacement, float radius)
    {
        // Substeps smaller than the radius prevent even a fast dash from skipping thin walls.
        int steps = Math.Max(1, (int)MathF.Ceiling(displacement.Length() / Math.Max(1f, radius * .35f)));
        Vector2 step = displacement / steps;
        for (int i = 0; i < steps; i++)
        {
            Vector2 nextX = Clamp(position + new Vector2(step.X, 0), radius);
            if (IsFree(nextX, radius)) position = nextX;
            Vector2 nextY = Clamp(position + new Vector2(0, step.Y), radius);
            if (IsFree(nextY, radius)) position = nextY;
        }
        return position;
    }
    public float? FirstWallHit(Vector2 from, Vector2 to, float radius)
    {
        if (Arena == null) return null;
        float? best = null;
        foreach (var wall in Arena.Walls)
        {
            float? t = MapGeometry.SegmentWallTime(from, to, radius, wall.Bounds);
            if (t.HasValue && (!best.HasValue || t.Value < best.Value)) best = t;
        }
        return best;
    }
    public bool HasLineOfSight(Vector2 from, Vector2 to) => !FirstWallHit(from, to, 0).HasValue;
    public IEnumerable<Fighter> EnemiesOf(Fighter fighter) => _fighters.Where(f => f.IsAlive && f.Team != fighter.Team);
    public Fighter? Find(int? id) => id.HasValue ? _fighters.FirstOrDefault(f => f.Id == id.Value && f.IsAlive) : null;
    internal void ReportKill(Fighter killer, Fighter victim) => Killed?.Invoke(new(killer.Name, victim.Name,
        killer.OwnerId != 0 ? killer.OwnerId : killer.Id, victim.OwnerId != 0 ? 0 : victim.Id));
    internal void ReportEnvironmentKill(string source, Fighter victim) => Killed?.Invoke(new(source, victim.Name, 0, victim.OwnerId != 0 ? 0 : victim.Id));
    public void Remove(Fighter fighter)
    {
        _fighters.Remove(fighter);
        foreach (var summon in _summons.Where(s => s.Fighter.OwnerId == fighter.Id).ToArray())
        { _fighters.Remove(summon.Fighter); _pending.Remove(summon.Fighter); _summons.Remove(summon); }
        _projectiles.RemoveAll(p => p.Owner == fighter || p.Owner.OwnerId == fighter.Id);
    }
    public void Taunt(Fighter offender, float radius)
    {
        Taunted?.Invoke(new(offender.Id, offender.Position, Time));
        foreach (var enemy in EnemiesOf(offender))
            if (Vector2.DistanceSquared(enemy.Position, offender.Position) <= radius * radius) enemy.OnTaunted(offender);
    }
    internal void AbilityPulse(Fighter fighter, AbilitySlot slot)
    {
        _pulses.Add(new(fighter.Position, fighter.Radius * 1.6f, true, Time + .18f));
        AbilityUsed?.Invoke(new(fighter.Id, slot, Time));
    }
    internal void ReportDamage(Fighter fighter, float amount)
    {
        if (amount <= 0) return;
        _damage.TryGetValue(fighter.Id, out var previous);
        _damage[fighter.Id] = (fighter.Position, previous.Amount + amount);
        if (!fighter.IsAlive)
        {
            var total = _damage[fighter.Id];
            Damaged?.Invoke(new(fighter.Id, total.Position, total.Amount, Time));
            _damage.Remove(fighter.Id);
        }
    }
    internal void ReportDamageDealt(Fighter attacker, Fighter victim, float amount)
    {
        if (amount > 0) DamageDealt?.Invoke(attacker, victim, amount);
    }
    public void Melee(Fighter attacker, float range, float hitRadius, float damage, float knockback = 0)
    {
        Vector2 center = attacker.Position + attacker.Facing * range;
        _pulses.Add(new(center, hitRadius, false, Time + .12f));
        foreach (var enemy in EnemiesOf(attacker))
            if (Vector2.DistanceSquared(center, enemy.Position) <= MathF.Pow(hitRadius + enemy.Radius, 2) && HasLineOfSight(attacker.Position, enemy.Position))
                enemy.TakeDamage(this, attacker, damage, attacker.Facing * knockback);
    }
    public void Area(Fighter attacker, float radius, float damage, float knockback = 0, EffectKind? effect = null, float duration = 0)
    {
        _pulses.Add(new(attacker.Position, radius, true, Time + .18f));
        foreach (var enemy in EnemiesOf(attacker))
        {
            Vector2 offset = enemy.Position - attacker.Position;
            if (offset.LengthSquared() > MathF.Pow(radius + enemy.Radius, 2) || !HasLineOfSight(attacker.Position, enemy.Position)) continue;
            enemy.TakeDamage(this, attacker, damage, Math2D.NormalizeOrZero(offset) * knockback);
            if (effect.HasValue) enemy.AddEffect(effect.Value, duration);
        }
    }
    public void Shoot(Fighter owner, float speed, float radius, float damage, float life,
        float knockback = 0, EffectKind? effect = null, float duration = 0)
    {
        _projectiles.Add(new Projectile(owner, owner.Position,
            owner.Facing * speed, radius, damage, life, knockback, effect, duration) { Id = _nextProjectileId++ });
    }
    public void SummonFog(Fighter owner, int? targetId, float duration)
    {
        var fog = new Fog("Фог", owner.Team, FindFreePosition(owner.Position + new Vector2(owner.Radius + 40, 0), 30));
        fog.Id = _nextId++; fog.OwnerId = owner.Id;
        _pending.Add(fog);
        _summons.Add((fog, Time + duration, targetId));
    }
    public void Update(float dt, IReadOnlyDictionary<int, FighterInput> inputs)
    {
        if (!float.IsFinite(dt) || dt <= 0 || dt > 0.1f) throw new ArgumentOutOfRangeException(nameof(dt), "Use fixed simulation steps up to 0.1 seconds.");
        ArgumentNullException.ThrowIfNull(inputs);
        Time += dt;
        _pulses.RemoveAll(pulse => pulse.ExpiresAt <= Time);
        foreach (var fighter in _fighters)
        {
            var summon = _summons.Find(s => s.Fighter == fighter);
            FighterInput input = summon.Fighter != null ? BotInput(fighter, Find(summon.Target)) :
                inputs.TryGetValue(fighter.Id, out var supplied) ? supplied : new FighterInput(Vector2.Zero, fighter.Position + fighter.Facing);
            fighter.Tick(this, input, dt);
        }
        MapRuntime?.Update(this, dt);
        foreach (var projectile in _projectiles.ToArray())
        {
            Vector2 start = projectile.Position;
            Vector2 end = start + projectile.Velocity * Math.Min(dt, projectile.Life);
            // Pick the first target on the segment, rather than relying on fighter insertion order.
            var targetHit = EnemiesOf(projectile.Owner)
                .Select(e => (Fighter: e, Hit: Math2D.SegmentCircleHitTime(start, end, e.Position, e.Radius + projectile.Radius)))
                .Where(hit => hit.Hit.HasValue)
                .OrderBy(hit => hit.Hit!.Value)
                .FirstOrDefault();
            float? wallHit = FirstWallHit(start, end, projectile.Radius);
            if (wallHit.HasValue && (!targetHit.Hit.HasValue || wallHit.Value <= targetHit.Hit.Value))
            {
                _projectiles.Remove(projectile);
            }
            else if (targetHit.Fighter != null && projectile.Owner.IsAlive)
            {
                targetHit.Fighter.TakeDamage(this, projectile.Owner, projectile.Damage, Math2D.NormalizeOrZero(projectile.Velocity) * projectile.Knockback);
                if (projectile.Effect.HasValue) targetHit.Fighter.AddEffect(projectile.Effect.Value, projectile.EffectDuration);
                _projectiles.Remove(projectile);
            }
            else
            {
                projectile.Position = end; projectile.Life -= dt;
                if (projectile.Life <= 0 || end.X < 0 || end.X > Width || end.Y < 0 || end.Y > Height) _projectiles.Remove(projectile);
            }
        }
        _damageTimer += dt;
        if (_damageTimer >= .2f)
        {
            _damageTimer = 0;
            foreach (var pair in _damage) Damaged?.Invoke(new(pair.Key, pair.Value.Position, pair.Value.Amount, Time));
            _damage.Clear();
        }
        foreach (var summon in _summons.Where(s => Time >= s.Expires || !s.Fighter.IsAlive).ToArray())
        { _fighters.Remove(summon.Fighter); _pending.Remove(summon.Fighter); _summons.Remove(summon); }
        _fighters.AddRange(_pending); _pending.Clear();
    }
    public Vector2 Navigate(Fighter bot, Fighter target) => _navigator.Direction(this, bot, target);
    public IReadOnlyList<Vector2> FindPath(Vector2 from, Vector2 to, float radius) => BotNavigator.BuildPath(this, from, to, radius);
    public Vector2 Navigate(Fighter bot, Vector2 target) => _navigator.Direction(this, bot, target);
    public FighterInput BotInput(Fighter bot, Fighter? preferred = null) => _bots.Decide(this, bot, preferred);
}
