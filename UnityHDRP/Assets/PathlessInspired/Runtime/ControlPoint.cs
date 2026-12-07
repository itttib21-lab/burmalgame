using System;

namespace Canyon
{
    /// <summary>Editable prototype rules. Values are seconds and simulation units, not final balance.</summary>
    [Serializable]
    public sealed class ControlPointConfig
    {
        public float radius = 145f;
        public float captureSeconds = 6f;
        public float scoreToWin = 100f;
        public float scorePerSecond = 1f;
        public float respawnSeconds = 5f;

        public void Validate()
        {
            if (!Positive(radius) || !Positive(captureSeconds) || !Positive(scoreToWin) ||
                !Positive(scorePerSecond) || !Positive(respawnSeconds))
                throw new ArgumentOutOfRangeException("Control point settings must be finite and positive.");
        }
        static bool Positive(float n) => n > 0 && !float.IsNaN(n) && !float.IsInfinity(n);
    }

    /// <summary>Pure fixed-step rules. A contested point does not capture or score.</summary>
    public sealed class ControlPoint
    {
        readonly ControlPointConfig config;
        readonly float[] scores = new float[2];
        public int Owner { get; private set; } = -1;
        public int CapturingTeam { get; private set; } = -1;
        public float Progress { get; private set; }
        public bool Contested { get; private set; }
        public int Winner { get; private set; } = -1;
        public float Score(int team) => scores[team];
        public ControlPoint(ControlPointConfig config) { config.Validate(); this.config = config; }
        public void Step(float dt, int blue, int red)
        {
            if (dt <= 0 || float.IsNaN(dt) || float.IsInfinity(dt) || blue < 0 || red < 0)
                throw new ArgumentOutOfRangeException(nameof(dt));
            if (Winner != -1) return;
            Contested = blue > 0 && red > 0;
            if (Contested) return;
            int present = blue > 0 ? 0 : red > 0 ? 1 : -1;
            float scoringTime = dt;
            if (present >= 0 && present != Owner)
            {
                if (CapturingTeam != present) { CapturingTeam = present; Progress = 0; }
                float needed = (1f - Progress) * config.captureSeconds;
                Progress = Math.Min(1f, Progress + dt / config.captureSeconds);
                // Existing owner scores until the switch; new owner scores only the remainder.
                if (dt >= needed)
                {
                    if (Owner >= 0) AddScore(Owner, needed);
                    if (Winner != -1) return;
                    Owner = present; CapturingTeam = -1; Progress = 0;
                    scoringTime = dt - needed;
                }
            }
            else if (present == Owner && present >= 0) { CapturingTeam = -1; Progress = 0; }
            if (Owner >= 0) AddScore(Owner, scoringTime);
        }
        void AddScore(int team, float dt)
        {
            scores[team] = Math.Min(config.scoreToWin, scores[team] + dt * config.scorePerSecond);
            if (scores[team] >= config.scoreToWin) Winner = team;
        }
    }
}
