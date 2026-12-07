using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using MellstroynostGame.Game;
using MellstroynostGame.Game.Maps;

namespace Canyon
{
    /// <summary>Prototype tuning; movement is in combat simulation units per second.</summary>
    [Serializable]
    public sealed class PayloadConfig
    {
        public float escortRadius = 150f;
        public float movementSpeed = 36f;
        public float roundSeconds = 180f;
        public float checkpointBonusSeconds = 30f;
        public float cartRadius = 25f;
        public void Validate()
        {
            if (!Positive(escortRadius) || !Positive(movementSpeed) || !Positive(roundSeconds) || !Positive(cartRadius) ||
                float.IsNaN(checkpointBonusSeconds) || float.IsInfinity(checkpointBonusSeconds) || checkpointBonusSeconds < 0)
                throw new ArgumentOutOfRangeException("Payload settings must be finite; speed, radius and duration must be positive, and checkpoint bonus must be nonnegative.");
        }
        static bool Positive(float x) => x > 0 && !float.IsNaN(x) && !float.IsInfinity(x);
    }

    public static class PayloadRoute
    {
        /// <summary>Tries opposing authored spawns in descending distance; no wall-crossing shortcut.</summary>
        public static IReadOnlyList<Vector2> Build(World world, ArenaDefinition map, float radius)
        {
            Vector2 start = world.FindFreePosition(map.Spawns[0], radius);
            foreach (var spawn in map.Spawns.Skip(1).OrderByDescending(p => Vector2.DistanceSquared(p, start)))
            {
                Vector2 end = world.FindFreePosition(spawn, radius);
                var path = world.FindPath(start, end, radius);
                if (path.Count >= 2 && Vector2.DistanceSquared(start, end) > 10000) return path;
            }
            return Array.Empty<Vector2>();
        }
    }

    /// <summary>Blue escorts, red contests; extra time lasts while a living attacker is in the zone.</summary>
    public sealed class Payload
    {
        readonly PayloadConfig config;
        readonly List<Vector2> route;
        readonly float totalLength;
        int segment;
        float distance;
        public Vector2 Position { get; private set; }
        public float TimeRemaining { get; private set; }
        public float Progress => Math.Min(1f, distance / totalLength);
        public bool Contested { get; private set; }
        public bool Moving { get; private set; }
        public bool Overtime { get; private set; }
        public int Checkpoints { get; private set; }
        public const int TotalCheckpoints = 2;
        public int Winner { get; private set; } = -1;
        public Payload(PayloadConfig config, IReadOnlyList<Vector2> path)
        {
            if (config == null || path == null) throw new ArgumentNullException();
            config.Validate(); this.config = config;
            route = new List<Vector2>();
            foreach (var p in path)
            {
                if (float.IsNaN(p.X) || float.IsNaN(p.Y) || float.IsInfinity(p.X) || float.IsInfinity(p.Y)) throw new ArgumentException("Invalid route point.");
                if (route.Count == 0 || Vector2.DistanceSquared(route[route.Count - 1], p) > .0001f) route.Add(p);
            }
            if (route.Count < 2) throw new ArgumentException("A payload route needs at least two distinct points.");
            for (int i = 1; i < route.Count; i++) totalLength += Vector2.Distance(route[i - 1], route[i]);
            Position = route[0]; TimeRemaining = config.roundSeconds;
        }
        public void Step(float dt, int attackers, int defenders)
        {
            if (dt <= 0 || float.IsNaN(dt) || float.IsInfinity(dt) || attackers < 0 || defenders < 0) throw new ArgumentOutOfRangeException(nameof(dt));
            if (Winner != -1) return;
            TimeRemaining = Math.Max(0, TimeRemaining - dt);
            Contested = attackers > 0 && defenders > 0;
            Moving = attackers > 0 && defenders == 0;
            if (Moving)
            {
                Advance(config.movementSpeed * dt);
                // Checkpoints at one and two thirds, awarded once even if one step crosses both.
                while (Checkpoints < TotalCheckpoints && Progress >= (Checkpoints + 1f) / (TotalCheckpoints + 1f))
                {
                    Checkpoints++;
                    TimeRemaining += config.checkpointBonusSeconds;
                }
            }
            if (Winner == 0) { Overtime = false; return; }
            Overtime = TimeRemaining <= 0 && attackers > 0;
            if (TimeRemaining <= 0 && !Overtime) { Winner = 1; Moving = false; }
        }
        void Advance(float remaining)
        {
            while (remaining > 0 && segment < route.Count - 1)
            {
                Vector2 target = route[segment + 1];
                float length = Vector2.Distance(Position, target);
                if (length <= .0001f) { distance += length; Position = target; segment++; continue; }
                float step = Math.Min(remaining, length);
                Position += (target - Position) * (step / length);
                distance += step; remaining -= step;
                if (step >= length) { Position = target; segment++; }
            }
            if (segment == route.Count - 1) { distance = totalLength; Winner = 0; Moving = false; }
        }
    }
}
