using System.Numerics;

namespace MellstroynostGame.Game;

/// <summary>Simulation state only. All damage and abilities are resolved by the owning World.</summary>
public abstract class Fighter
{
    private readonly Dictionary<AbilitySlot, float> _cooldowns = new();
    private readonly List<StatusEffect> _effects = new();
    private readonly Queue<(float Time, Vector2 Position, float Health)> _history = new();
    private readonly HashSet<int> _dashHits = new();
    private float _shieldRemaining;
    private float _dashRemaining;
    private float _dashDamage;
    private float _dashStun;

    protected Fighter(string name, int team, Vector2 position, float health, float speed, float radius)
    {
        Name = name; Team = team; Position = position; BaseMaxHealth = health;
        Health = health; BaseSpeed = speed; BaseRadius = radius;
    }

    public int Id { get; internal set; }
    public int OwnerId { get; internal set; }
    public string Name { get; }
    public int Team { get; }
    public Vector2 Position { get; internal set; }
    public Vector2 Velocity { get; internal set; }
    public Vector2 Facing { get; internal set; } = Vector2.UnitX;
    public float Health { get; internal set; }
    public float BaseMaxHealth { get; }
    public float BaseSpeed { get; }
    public float BaseRadius { get; }
    public float MaxHealth => BaseMaxHealth * (HasEffect(EffectKind.SizeBoost) ? 1.5f : 1f);
    public virtual float Radius => BaseRadius * (HasEffect(EffectKind.SizeBoost) ? 1.45f : 1f);
    public bool IsAlive => Health > 0;
    public float Shield { get; private set; }
    public float ShieldRemaining => _shieldRemaining;
    public int? LastAttackerId { get; private set; }
    public abstract string CharacterId { get; }
    public virtual string DisplayCharacterId => CharacterId;
    public virtual string DisplayName => Name;
    public virtual float DisplayRadius => Radius;
    protected virtual float Acceleration => 1800f;
    protected virtual bool CanUseAbilityWhileStunned => false;
    protected virtual bool RequiresMovement(AbilitySlot slot) => false;
    public IReadOnlyList<StatusEffect> Effects => _effects.AsReadOnly();
    public float CooldownMaximum(AbilitySlot slot) => BaseCooldown(slot);
    public float Cooldown(AbilitySlot slot) => _cooldowns.GetValueOrDefault(slot);
    public bool HasEffect(EffectKind kind) => _effects.Any(e => e.Kind == kind && e.Remaining > 0);
    private float Magnitude(EffectKind kind, float fallback) => _effects.Where(e => e.Kind == kind && e.Remaining > 0).Select(e => e.Magnitude).DefaultIfEmpty(fallback).Max();
    public float DamageMultiplier => Magnitude(EffectKind.DamageBoost, 1f);
    public float SpeedMultiplier => Magnitude(EffectKind.SpeedBoost, 1f) * (HasEffect(EffectKind.Slow) ? 0.55f : 1f);
    public float AttackSpeedMultiplier => Magnitude(EffectKind.AttackSpeedBoost, 1f);

    public void AddEffect(EffectKind kind, float duration, float magnitude = 1f)
    {
        if (duration <= 0 || !IsAlive) return;
        if (HasEffect(EffectKind.SpawnProtection) && (kind is EffectKind.Stun or EffectKind.Root or EffectKind.Slow or EffectKind.Blind or EffectKind.Slippery)) return;
        var current = _effects.Find(e => e.Kind == kind);
        if (current == null) _effects.Add(new StatusEffect(kind, duration, magnitude));
        else { current.Remaining = Math.Max(current.Remaining, duration); current.Magnitude = Math.Max(current.Magnitude, magnitude); }
    }

    public void RemoveEffect(EffectKind kind) => _effects.RemoveAll(e => e.Kind == kind);
    public void Cleanse() => _effects.RemoveAll(e => e.Kind is EffectKind.Stun or EffectKind.Root or EffectKind.Slow or EffectKind.Blind or EffectKind.Slippery);
    public void Heal(float amount) { if (IsAlive && amount > 0) Health = Math.Min(MaxHealth, Health + amount); }

    /// <summary>Refreshes a temporary shield without stacking multiple grants.</summary>
    public void GrantShield(float amount, float duration)
    {
        if (!IsAlive || !float.IsFinite(amount) || !float.IsFinite(duration) || amount <= 0 || duration <= 0) return;
        Shield = Math.Max(Shield, amount);
        _shieldRemaining = Math.Max(_shieldRemaining, duration);
    }
    private float AbsorbShield(float damage)
    {
        float absorbed = Math.Min(Shield, damage);
        Shield -= absorbed;
        if (Shield <= 0) _shieldRemaining = 0;
        return damage - absorbed;
    }

    internal void TakeDamage(World world, Fighter attacker, float damage, Vector2 knockback)
    {
        if (!IsAlive || HasEffect(EffectKind.SpawnProtection) || !attacker.IsAlive || Team == attacker.Team || damage <= 0) return;
        LastAttackerId = attacker.Id;
        OnAttacked(attacker);
        float before = Health;
        Health = Math.Max(0, Health - AbsorbShield(damage * attacker.DamageMultiplier));
        world.ReportDamage(this, before - Health);
        world.ReportDamageDealt(attacker, this, before - Health);
        Velocity += knockback;
        if (!IsAlive) { Shield = 0; _shieldRemaining = 0; world.ReportKill(attacker, this); }
    }

    internal void TakeEnvironmentDamage(World world, float damage, string source)
    {
        if (!IsAlive || HasEffect(EffectKind.SpawnProtection) || damage <= 0) return;
        float before = Health;
        Health = Math.Max(0, Health - AbsorbShield(damage));
        world.ReportDamage(this, before - Health);
        if (!IsAlive) { Shield = 0; _shieldRemaining = 0; world.ReportEnvironmentKill(source, this); }
    }

    protected virtual void OnAttacked(Fighter attacker) { }
    public virtual void OnTaunted(Fighter offender) { }
    protected virtual void BeforeAttack() { }
    protected virtual void OnTick(World world, float dt) { }
    protected abstract bool UsePrimary(World world, Vector2 aim);
    protected abstract bool UseSecondary(World world, Vector2 aim);
    protected abstract bool UseAbility(World world, Vector2 aim);
    protected abstract bool UseUltimate(World world, Vector2 aim);
    protected abstract float BaseCooldown(AbilitySlot slot);

    internal void Tick(World world, FighterInput input, float dt)
    {
        if (!IsAlive) return;
        if (_shieldRemaining > 0) { _shieldRemaining = Math.Max(0, _shieldRemaining - dt); if (_shieldRemaining == 0) Shield = 0; }
        foreach (var slot in Enum.GetValues<AbilitySlot>()) _cooldowns[slot] = Math.Max(0, Cooldown(slot) - dt);
        foreach (var effect in _effects) effect.Remaining -= dt;
        _effects.RemoveAll(e => e.Remaining <= 0);
        Health = Math.Min(Health, MaxHealth);
        _history.Enqueue((world.Time, Position, Health));
        while (_history.Count > 1 && _history.Peek().Time < world.Time - 3.1f) _history.Dequeue();
        OnTick(world, dt);
        Position = world.FindFreePosition(Position, Radius);
        Vector2 aim = Math2D.NormalizeOrZero(input.Aim - Position);
        if (aim != Vector2.Zero) Facing = aim;

        if (HasEffect(EffectKind.Stun) && CanUseAbilityWhileStunned)
            TryUse(world, AbilitySlot.Ability, input.Ability, input.Aim);
        else if (!HasEffect(EffectKind.Stun))
        {
            if (input.Taunt) world.Taunt(this, 180);
            TryUse(world, AbilitySlot.Primary, input.Primary, input.Aim);
            TryUse(world, AbilitySlot.Secondary, input.Secondary, input.Aim);
            TryUse(world, AbilitySlot.Ability, input.Ability, input.Aim);
            TryUse(world, AbilitySlot.Ultimate, input.Ultimate, input.Aim);
        }

        // A size-changing ability can enlarge the collision circle next to a wall.
        Position = world.FindFreePosition(Position, Radius);
        if (_dashRemaining > 0)
        {
            if (HasEffect(EffectKind.Stun) || HasEffect(EffectKind.Root)) { _dashRemaining = 0; Velocity = Vector2.Zero; }
            else
            {
                Vector2 start = Position;
                Position = world.Move(Position, Velocity * dt, Radius);
                if (Vector2.DistanceSquared(Position, start + Velocity * dt) > .01f) _dashRemaining = 0;
                foreach (var enemy in world.EnemiesOf(this))
                    if (!_dashHits.Contains(enemy.Id) && world.HasLineOfSight(start, enemy.Position) && Math2D.SegmentHitsCircle(start, Position, enemy.Position, Radius + enemy.Radius))
                    {
                        _dashHits.Add(enemy.Id);
                        enemy.TakeDamage(world, this, _dashDamage, Facing * 230);
                        enemy.AddEffect(EffectKind.Stun, _dashStun);
                    }
                _dashRemaining -= dt;
                if (_dashRemaining <= 0) Velocity *= 0.2f;
                return;
            }
        }
        Vector2 desired = HasEffect(EffectKind.Stun) || HasEffect(EffectKind.Root) ? Vector2.Zero : Math2D.ClampLength(input.Move, 1) * BaseSpeed * SpeedMultiplier;
        Velocity = MoveTowards(Velocity, desired, Acceleration * (HasEffect(EffectKind.Slippery) ? .15f : 1f) * dt);
        if (HasEffect(EffectKind.Root) || HasEffect(EffectKind.Stun)) Velocity = Vector2.Zero;
        Vector2 beforeMove = Position;
        Position = world.Move(Position, Velocity * dt, Radius);
        if (Math.Abs(Position.X - (beforeMove.X + Velocity.X * dt)) > .01f) Velocity = new Vector2(0, Velocity.Y);
        if (Math.Abs(Position.Y - (beforeMove.Y + Velocity.Y * dt)) > .01f) Velocity = new Vector2(Velocity.X, 0);
    }

    private void TryUse(World world, AbilitySlot slot, bool requested, Vector2 aim)
    {
        if (!requested || Cooldown(slot) > 0 || !IsAlive || (HasEffect(EffectKind.Root) && RequiresMovement(slot))) return;
        bool success = slot switch
        {
            AbilitySlot.Primary => UsePrimary(world, aim), AbilitySlot.Secondary => UseSecondary(world, aim),
            AbilitySlot.Ability => UseAbility(world, aim), AbilitySlot.Ultimate => UseUltimate(world, aim), _ => false
        };
        if (success)
        {
            _cooldowns[slot] = BaseCooldown(slot) / (slot == AbilitySlot.Primary ? AttackSpeedMultiplier : 1f);
            if (slot != AbilitySlot.Primary) world.AbilityPulse(this, slot);
        }
    }

    protected void AttackStarted() => BeforeAttack();
    protected void Dash(Vector2 direction, float speed, float duration, float damage, float stun)
    {
        _dashHits.Clear(); _dashRemaining = duration; _dashDamage = damage; _dashStun = stun;
        Velocity = Math2D.NormalizeOrZero(direction) * speed;
    }
    protected bool Rewind(World world, float seconds)
    {
        float target = world.Time - seconds;
        if (_history.Count == 0 || _history.Peek().Time > target + 0.0001f) return false;
        var snapshot = _history.Last(s => s.Time <= target + 0.0001f);
        Position = world.FindFreePosition(snapshot.Position, Radius); Health = Math.Min(MaxHealth, snapshot.Health); Velocity = Vector2.Zero;
        return true;
    }
    private static Vector2 MoveTowards(Vector2 from, Vector2 to, float maxDelta)
    {
        Vector2 diff = to - from;
        return diff.LengthSquared() <= maxDelta * maxDelta ? to : from + Vector2.Normalize(diff) * maxDelta;
    }
}
