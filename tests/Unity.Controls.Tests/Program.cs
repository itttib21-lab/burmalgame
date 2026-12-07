using System.Numerics;
using Canyon;
using MellstroynostGame.Game.Maps;

var map = ArenaRegistry.CreateDefault().Get("bird");
var rig = new ThirdPersonRig();
int failures = 0;
void Check(string name, bool condition) { if (!condition) { Console.Error.WriteLine("FAIL: " + name); failures++; } }
foreach (var spawn in map.Spawns)
{
    rig.Reset(spawn, map);
    Vector2 forward = rig.Forward;
    Vector2 unityRight = new(forward.Y, -forward.X);
    Check("D moves screen-right", Vector2.Dot(UnityThirdPersonInput.Movement(rig, 1, 0), unityRight) > .99f);
    Check("A moves screen-left", Vector2.Dot(UnityThirdPersonInput.Movement(rig, -1, 0), unityRight) < -.99f);
    Check("W moves forwards", Vector2.Dot(UnityThirdPersonInput.Movement(rig, 0, 1), forward) > .99f);
    UnityThirdPersonInput.Look(rig, .2f, 0);
    Check("mouse right turns toward Unity screen-right", Vector2.Dot(rig.Forward - forward, unityRight) > 0);
    float pitch = rig.Pitch;
    UnityThirdPersonInput.Look(rig, 0, .2f);
    Check("mouse up looks up", rig.Pitch > pitch);
}
rig.Reset(map.Spawns[0], map);
float yaw = rig.Yaw, pitch0 = rig.Pitch;
UnityThirdPersonInput.Look(rig, .2f, .1f, 1f, false, false);
float normalYawDelta = rig.Yaw - yaw, normalPitchDelta = rig.Pitch - pitch0;
rig.Reset(map.Spawns[0], map);
UnityThirdPersonInput.Look(rig, .2f, .1f, 1f, true, true);
Check("opt-in inversion reverses both axes", Math.Abs((rig.Yaw - yaw) + normalYawDelta) < .0001f && Math.Abs((rig.Pitch - pitch0) + normalPitchDelta) < .0001f);
rig.Reset(map.Spawns[0], map);
UnityThirdPersonInput.Look(rig, .2f, 0, 2f, false, false);
Check("sensitivity scales yaw", Math.Abs((rig.Yaw - yaw) - 2 * normalYawDelta) < .0001f);
Check("sensitivity values clamped", MatchSettings.ClampSensitivity(-10) == .25f && MatchSettings.ClampSensitivity(500) == 2.5f && MatchSettings.ClampSensitivity(float.NaN) == 1f);
var pause = new MatchPauseState();
Check("cannot pause menu or finished match", !pause.Pause(false, false) && !pause.Pause(true, true));
Check("pause active match", pause.Pause(true, false) && pause.Paused && !pause.Pause(true, false));
pause.RequestExit();
Check("exit needs confirmation", pause.ConfirmExit && !pause.Resume() && pause.Paused);
pause.CancelExit();
Check("cancel exit and resume", !pause.ConfirmExit && pause.Resume() && !pause.Paused && !pause.Resume());
pause.Pause(true, false); pause.RequestExit(); pause.Reset();
Check("cleanup clears pause and confirmation", !pause.Paused && !pause.ConfirmExit);
if (failures > 0) return 1;
Console.WriteLine("Unity camera and movement controls passed.");
return 0;
