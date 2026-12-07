using System.Numerics;

namespace MellstroynostGame.Network;

/// <summary>Render one snapshot behind; never extrapolate. Large moves (e.g. blink) snap.</summary>
public sealed class SnapshotInterpolator
{
    private MatchSnapshot? _previous, _current;
    private float _elapsed;
    private float _interval = 1f / 15;
    public MatchSnapshot? Latest => _current;
    public bool Push(MatchSnapshot snapshot)
    {
        if (_current != null && (snapshot.Round < _current.Round || snapshot.Sequence <= _current.Sequence ||
            (snapshot.Round == _current.Round && snapshot.Time < _current.Time))) return false;
        _previous = _current?.Round == snapshot.Round ? _current : null; _current = snapshot;
        if (_previous != null) _interval = Math.Clamp(snapshot.Time - _previous.Time, .01f, .25f);
        _elapsed = 0;
        return true;
    }
    public void Update(float dt) => _elapsed += Math.Max(0, dt);
    public MatchSnapshot? Sample()
    {
        if (_current == null || _previous == null) return _current;
        float t = Math.Clamp(_elapsed / _interval, 0, 1);
        var old = _previous.Fighters.ToDictionary(f => f.Id);
        var fighters = _current.Fighters.Select(f =>
        {
            if (!old.TryGetValue(f.Id, out var before) || Vector2.DistanceSquared(before.Position, f.Position) > 120 * 120) return f;
            return f with { Position = Vector2.Lerp(before.Position, f.Position, t), Facing = Vector2.Lerp(before.Facing, f.Facing, t) };
        }).ToArray();
        var previousShots = _previous.Projectiles.ToDictionary(p => p.Id);
        var shots = _current.Projectiles.Select(p => previousShots.TryGetValue(p.Id, out var oldShot)
            ? p with { Position = Vector2.Lerp(oldShot.Position, p.Position, t) } : p).ToArray();
        return _current with { Fighters = fighters, Projectiles = shots };
    }
}
