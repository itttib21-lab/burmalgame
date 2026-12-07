using System.Numerics;

namespace MellstroynostGame.Game.Maps;

/// <summary>Small cached grid search so local bots can route around authored walls.</summary>
internal sealed class BotNavigator
{
    private const float Cell = 50;
    private readonly Dictionary<int, (float NextSearch, float Radius, Vector2 Goal, List<Vector2> Route)> _cache = new();
    private static readonly (int X, int Y)[] Steps = [(1,0),(-1,0),(0,1),(0,-1),(1,1),(1,-1),(-1,1),(-1,-1)];

    public Vector2 Direction(World world, Fighter bot, Fighter target)
        => Direction(world, bot, target.Position);

    public Vector2 Direction(World world, Fighter bot, Vector2 target)
    {
        Vector2 direct = target - bot.Position;
        if (!world.FirstWallHit(bot.Position, target, bot.Radius).HasValue)
        { _cache.Remove(bot.Id); return Math2D.NormalizeOrZero(direct); }
        if (!_cache.TryGetValue(bot.Id, out var cache) || world.Time >= cache.NextSearch || Math.Abs(cache.Radius - bot.Radius) > 1 || Vector2.DistanceSquared(cache.Goal, target) > 80 * 80)
        {
            cache = (world.Time + .6f, bot.Radius, target, FindRoute(world, bot.Position, target, bot.Radius));
            _cache[bot.Id] = cache;
        }
        while (cache.Route.Count > 0 && Vector2.DistanceSquared(cache.Route[0], bot.Position) < 18 * 18) cache.Route.RemoveAt(0);
        return cache.Route.Count == 0 ? Math2D.NormalizeOrZero(direct) : Math2D.NormalizeOrZero(cache.Route[0] - bot.Position);
    }

    /// <summary>Returns a collision-free path including endpoints, or an empty list when no path exists.</summary>
    public static List<Vector2> BuildPath(World world, Vector2 from, Vector2 to, float radius)
    {
        if (!world.IsFree(from, radius) || !world.IsFree(to, radius)) return new();
        if (!world.FirstWallHit(from, to, radius).HasValue) return new() { from, to };
        var route = FindRoute(world, from, to, radius);
        if (route.Count == 0) return route;
        route.Insert(0, from);
        route.Add(to);
        return route;
    }

    private static List<Vector2> FindRoute(World world, Vector2 from, Vector2 to, float radius)
    {
        int cols = (int)(world.Width / Cell), rows = (int)(world.Height / Cell);
        Vector2 Point((int x, int y) cell) => new((cell.x + .5f) * Cell, (cell.y + .5f) * Cell);
        (int x, int y)? Nearest(Vector2 p)
        {
            var options = new List<(int x, int y)>();
            int cx = (int)(p.X / Cell), cy = (int)(p.Y / Cell);
            for (int y = Math.Max(0, cy - 3); y <= Math.Min(rows - 1, cy + 3); y++)
                for (int x = Math.Max(0, cx - 3); x <= Math.Min(cols - 1, cx + 3); x++)
                    if (world.IsFree(Point((x, y)), radius) && !world.FirstWallHit(p, Point((x, y)), radius).HasValue) options.Add((x, y));
            return options.Count == 0 ? null : options.OrderBy(c => Vector2.DistanceSquared(Point(c), p)).First();
        }
        var start = Nearest(from); var end = Nearest(to);
        if (!start.HasValue || !end.HasValue) return new();
        var queue = new Queue<(int x, int y)>();
        var parent = new Dictionary<(int x, int y), (int x, int y)> { [start.Value] = start.Value };
        queue.Enqueue(start.Value);
        while (queue.Count > 0 && !parent.ContainsKey(end.Value))
        {
            var current = queue.Dequeue();
            foreach (var step in Steps)
            {
                var next = (x: current.x + step.X, y: current.y + step.Y);
                if (next.x < 0 || next.y < 0 || next.x >= cols || next.y >= rows || parent.ContainsKey(next)) continue;
                Vector2 p = Point(next);
                if (!world.IsFree(p, radius) || world.FirstWallHit(Point(current), p, radius).HasValue) continue;
                parent[next] = current; queue.Enqueue(next);
            }
        }
        if (!parent.ContainsKey(end.Value)) return new();
        var route = new List<Vector2>();
        for (var p = end.Value; p != start.Value; p = parent[p]) route.Add(Point(p));
        route.Add(Point(start.Value)); route.Reverse();
        return route;
    }
}
