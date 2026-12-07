using System;

namespace Canyon
{
    /// <summary>Camera preference range is shared by persistence, UI and input tests.</summary>
    public static class MatchSettings
    {
        public const float MinSensitivity = .25f;
        public const float MaxSensitivity = 2.5f;
        public static float ClampSensitivity(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return 1f;
            return Math.Max(MinSensitivity, Math.Min(MaxSensitivity, value));
        }
    }

    /// <summary>Pure pause and exit-confirmation state; does not control Unity time itself.</summary>
    public sealed class MatchPauseState
    {
        public bool Paused { get; private set; }
        public bool ConfirmExit { get; private set; }
        public bool Pause(bool inMatch, bool ended)
        {
            if (!inMatch || ended || Paused) return false;
            Paused = true; ConfirmExit = false; return true;
        }
        public bool Resume()
        {
            if (!Paused || ConfirmExit) return false;
            Paused = false; return true;
        }
        public void RequestExit() { if (Paused) ConfirmExit = true; }
        public void CancelExit() { ConfirmExit = false; }
        public void Reset() { Paused = false; ConfirmExit = false; }
    }
}
