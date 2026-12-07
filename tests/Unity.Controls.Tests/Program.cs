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
    float yaw = rig.Yaw;
    UnityThirdPersonInput.Look(rig, .2f, 0);
    Check("mouse right turns toward Unity screen-right", Vector2.Dot(rig.Forward - forward, unityRight) > 0);
    float pitch = rig.Pitch;
    UnityThirdPersonInput.Look(rig, 0, .2f);
    Check("mouse up looks up", rig.Pitch > pitch);
}
if (failures > 0) return 1;
Console.WriteLine("Unity camera and movement controls passed.");
return 0;
