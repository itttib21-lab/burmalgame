using System.Numerics;
using MellstroynostGame.Game;
using MellstroynostGame.Language;
using MellstroynostGame.Rendering;
using Raylib_cs;

namespace MellstroynostGame.UI;

public readonly record struct VisualFighter(int Id, Vector2 Position, string CharacterId, bool Alive);
public sealed class JuiceSystem
{
    private sealed record Particle(Vector2 Position, Vector2 Velocity, float Remaining, float Total, float Size, string Kind);
    private sealed record Number(Vector2 Position, float Amount, float Remaining);
    private sealed record Bubble(int FighterId, Vector2 Position, float Remaining);
    private readonly List<Particle> _particles = new();
    private readonly List<Number> _numbers = new();
    private readonly List<Bubble> _bubbles = new();
    private readonly Dictionary<int, float> _emitters = new();
    private float _shake;
    public Vector2 ShakeOffset { get; private set; }
    public void Clear() { _particles.Clear(); _numbers.Clear(); _bubbles.Clear(); _emitters.Clear(); _shake = 0; ShakeOffset = Vector2.Zero; }
    public void Damage(DamageEvent e) { if (e.Amount > 0) _numbers.Add(new(e.Position, e.Amount, .85f)); }
    public void Ability(AbilityEvent e) { if (e.Slot == AbilitySlot.Ultimate) _shake = .25f; }
    public void Taunt(TauntEvent e) { _bubbles.RemoveAll(b => b.FighterId == e.FighterId); _bubbles.Add(new(e.FighterId, e.Position, 1.8f)); }
    public void Update(float dt, IEnumerable<VisualFighter> fighters)
    {
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            var p = _particles[i] with { Position = _particles[i].Position + _particles[i].Velocity * dt, Remaining = _particles[i].Remaining - dt };
            if (p.Remaining <= 0) _particles.RemoveAt(i); else _particles[i] = p;
        }
        for (int i = _numbers.Count - 1; i >= 0; i--)
        {
            var n = _numbers[i] with { Remaining = _numbers[i].Remaining - dt };
            if (n.Remaining <= 0) _numbers.RemoveAt(i); else _numbers[i] = n;
        }
        for (int i = _bubbles.Count - 1; i >= 0; i--)
        {
            var b = _bubbles[i] with { Remaining = _bubbles[i].Remaining - dt };
            if (b.Remaining <= 0) _bubbles.RemoveAt(i); else _bubbles[i] = b;
        }
        foreach (var f in fighters.Where(f => f.Alive))
        {
            float left = _emitters.GetValueOrDefault(f.Id) - dt;
            if (left <= 0 && _particles.Count < 350)
            {
                float angle = Random.Shared.NextSingle() * MathF.Tau;
                Vector2 offset = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 20;
                Vector2 velocity = new Vector2(offset.X * .35f, -15 - Random.Shared.NextSingle() * 20);
                _particles.Add(new(f.Position + offset, velocity, .7f, .7f, 3 + Random.Shared.NextSingle() * 3, f.CharacterId));
                left = .12f;
            }
            _emitters[f.Id] = left;
        }
        _shake = Math.Max(0, _shake - dt);
        ShakeOffset = _shake > 0 ? new Vector2((Random.Shared.NextSingle() - .5f) * 7, (Random.Shared.NextSingle() - .5f) * 7) : Vector2.Zero;
    }
    public void DrawWorld3D()
    {
        foreach (var p in _particles)
        {
            int alpha = (int)(Math.Clamp(p.Remaining / p.Total, 0, 1) * 180);
            Color c = p.Kind switch { "fog" => new Color(70, 73, 86, alpha), "mytya" => new Color(150, 230, 250, alpha),
                "spider" => new Color(230, 230, 224, alpha), _ => new Color(255, 212, 99, alpha) };
            Vector3 pos = new(p.Position.X, 25 + (1 - p.Remaining / p.Total) * 45, p.Position.Y);
            if (p.Kind is "spider" or "mytya") Raylib.DrawSphereWires(pos, p.Size, 4, 6, c);
            else Raylib.DrawSphere(pos, p.Size, c);
        }
    }
    public void DrawOverlay3D(CyrillicFont font, IEnumerable<VisualFighter> fighters, Func<string, string> translate, Camera3D camera)
    {
        foreach (var n in _numbers)
        {
            float height = 60 + (1 - n.Remaining / .85f) * 50;
            if (Battle3D.Project(new Vector3(n.Position.X, height, n.Position.Y), camera, out var screen))
                font.Draw("-" + MathF.Ceiling(n.Amount), screen, 20, Color.Yellow);
        }
        var positions = fighters.ToDictionary(f => f.Id, f => f.Position);
        foreach (var bubble in _bubbles)
        {
            Vector2 world = positions.GetValueOrDefault(bubble.FighterId, bubble.Position);
            if (!Battle3D.Project(new Vector3(world.X, 85, world.Y), camera, out var screen)) continue;
            screen += new Vector2(-50, -20);
            Raylib.DrawRectangle((int)screen.X, (int)screen.Y, 110, 27, new Color(245, 248, 237, 230));
            font.Draw(translate("Ну что, друг!"), screen + new Vector2(6, 6), 13, Color.Black);
        }
    }
    public void Draw(CyrillicFont font, IEnumerable<VisualFighter> fighters, Func<string, string> translate)
    {
        foreach (var p in _particles)
        {
            int alpha = (int)(Math.Clamp(p.Remaining / p.Total, 0, 1) * 160);
            Color c = p.Kind switch { "fog" => new Color(35, 38, 49, alpha), "mytya" => new Color(150, 230, 250, alpha),
                "spider" => new Color(230, 230, 224, alpha), _ => new Color(255, 212, 99, alpha) };
            if (p.Kind is "spider" or "mytya") Raylib.DrawCircleLinesV(p.Position, p.Size, c); else Raylib.DrawCircleV(p.Position, p.Size, c);
        }
        foreach (var n in _numbers) font.Draw("-" + MathF.Ceiling(n.Amount), n.Position, 20, Color.Yellow);
        var positions = fighters.ToDictionary(f => f.Id, f => f.Position);
        foreach (var b in _bubbles)
        {
            Vector2 p = positions.GetValueOrDefault(b.FighterId, b.Position) + new Vector2(-45, -78);
            Raylib.DrawRectangle((int)p.X, (int)p.Y, 110, 27, new Color(245, 248, 237, 230));
            font.Draw(translate("Ну что, друг!"), p + new Vector2(6, 6), 13, Color.Black);
        }
    }
}
