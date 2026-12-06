using System.Numerics;

namespace MellstroynostGame.Game.Maps;

public static class MapGeometry
{
    public static bool CircleIntersectsRect(Vector2 center, float radius, MapRect rect)
    {
        float x = Math.Clamp(center.X, rect.X, rect.Right), y = Math.Clamp(center.Y, rect.Y, rect.Bottom);
        return Vector2.DistanceSquared(center, new Vector2(x, y)) < radius * radius - 0.001f;
    }

    // Exact swept-circle vs rectangle: face crossings plus rounded corner intersections.
    public static float? SegmentWallTime(Vector2 from, Vector2 to, float radius, MapRect wall)
    {
        if (CircleIntersectsRect(from, radius, wall)) return 0;
        Vector2 d = to - from;
        float? best = null;
        bool Inside(Vector2 point)
        {
            float x = Math.Clamp(point.X, wall.X, wall.Right), y = Math.Clamp(point.Y, wall.Y, wall.Bottom);
            if (radius == 0) return point.X >= wall.X && point.X <= wall.Right && point.Y >= wall.Y && point.Y <= wall.Bottom;
            return Vector2.DistanceSquared(point, new Vector2(x, y)) < radius * radius;
        }
        void Consider(float t)
        {
            if (t < 0 || t > 1) return;
            // Contact at the start should not block a projectile or bot moving away from a wall.
            if (t < 1e-6f && !Inside(from + d * Math.Min(1, 1e-4f))) return;
            if (!best.HasValue || t < best.Value) best = t;
        }
        if (MathF.Abs(d.X) > 1e-6f)
        {
            float t1 = (wall.X - radius - from.X) / d.X, y1 = from.Y + t1 * d.Y;
            float t2 = (wall.Right + radius - from.X) / d.X, y2 = from.Y + t2 * d.Y;
            if (y1 >= wall.Y && y1 <= wall.Bottom) Consider(t1);
            if (y2 >= wall.Y && y2 <= wall.Bottom) Consider(t2);
        }
        if (MathF.Abs(d.Y) > 1e-6f)
        {
            float t1 = (wall.Y - radius - from.Y) / d.Y, x1 = from.X + t1 * d.X;
            float t2 = (wall.Bottom + radius - from.Y) / d.Y, x2 = from.X + t2 * d.X;
            if (x1 >= wall.X && x1 <= wall.Right) Consider(t1);
            if (x2 >= wall.X && x2 <= wall.Right) Consider(t2);
        }
        foreach (Vector2 corner in new[] { new Vector2(wall.X, wall.Y), new Vector2(wall.Right, wall.Y), new Vector2(wall.X, wall.Bottom), new Vector2(wall.Right, wall.Bottom) })
        {
            float? t = Math2D.SegmentCircleHitTime(from, to, corner, radius);
            if (t.HasValue) Consider(t.Value);
        }
        return best;
    }
}

/// <summary>Top-left camera in world units, smoothed then constrained to the map.</summary>
public sealed class ArenaCamera(float viewportWidth, float viewportHeight)
{
    public Vector2 TopLeft { get; private set; }
    private static float Bound(float value, float map, float view) => map <= view ? (map - view) / 2 : Math.Clamp(value, 0, map - view);
    public void Reset(Vector2 target, float mapWidth, float mapHeight) => TopLeft = Desired(target, mapWidth, mapHeight);
    public void Update(Vector2 target, float mapWidth, float mapHeight, float dt)
    {
        Vector2 next = Vector2.Lerp(TopLeft, Desired(target, mapWidth, mapHeight), 1 - MathF.Exp(-8 * Math.Max(0, dt)));
        TopLeft = new(Bound(next.X, mapWidth, viewportWidth), Bound(next.Y, mapHeight, viewportHeight));
    }
    private Vector2 Desired(Vector2 target, float mapWidth, float mapHeight) =>
        new(Bound(target.X - viewportWidth / 2, mapWidth, viewportWidth), Bound(target.Y - viewportHeight / 2, mapHeight, viewportHeight));
    public Vector2 ScreenToWorld(Vector2 screen) => screen + TopLeft;
}
