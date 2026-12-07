// Compile-only stand-ins, not a substitute for running the Unity editor.
using System;
namespace UnityEngine
{
 public class Object { public string name; public static implicit operator bool(Object x)=>x!=null; public static void Destroy(Object x){} }
 public class Component:Object { public GameObject gameObject=new GameObject(); public Transform transform => gameObject.transform; public T GetComponent<T>() where T:class=>default; }
 public class Behaviour:Component { public bool enabled; }
 public class MonoBehaviour:Behaviour { }
 public class ScriptableObject:Object { public static T CreateInstance<T>() where T:new()=>new T(); }
 public class GameObject:Object { public GameObject(string n="") { name=n; transform=new Transform(); } public Transform transform; public string tag; public int layer; public static GameObject CreatePrimitive(PrimitiveType p)=>new GameObject(); public T AddComponent<T>() where T:new()=>new T(); public T GetComponent<T>() where T:class=>default; public void SetActive(bool v){} }
 public class Transform:Object { public GameObject gameObject; public Vector3 position,localPosition,localScale; public Quaternion rotation,localRotation; public Transform parent; public int childCount; public void SetParent(Transform t,bool w){} public Transform GetChild(int i)=>null; public void Rotate(float x,float y,float z){} public void LookAt(Vector3 v){} }
 public struct Vector3 { public float x,y,z; public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;} public static Vector3 zero=>new Vector3(); public static Vector3 one=>new Vector3(1,1,1); public static Vector3 up=>new Vector3(0,1,0); public static Vector3 operator +(Vector3 a,Vector3 b)=>a; public static Vector3 operator *(Vector3 a,float b)=>a; }
 public struct Quaternion { public static Quaternion identity=>new Quaternion(); public static Quaternion Euler(float x,float y,float z)=>new Quaternion(); public static Quaternion LookRotation(Vector3 v)=>new Quaternion(); public static Quaternion LookRotation(Vector3 v,Vector3 u)=>new Quaternion(); public static Quaternion Slerp(Quaternion a,Quaternion b,float t)=>a; }
 public struct Color { public float r,g,b,a; public Color(float r,float g,float b,float a=1){this.r=r;this.g=g;this.b=b;this.a=a;} public static Color white=>new Color(); public static Color Lerp(Color a,Color b,float t)=>a; }
 public static class Mathf { public const float PI=(float)Math.PI; public static float Sin(float f)=>0; public static float Cos(float f)=>0; public static float Exp(float f)=>0; public static float Abs(float f)=>0; public static float Min(float a,float b)=>0; public static float Max(float a,float b)=>0; public static int Max(int a,int b)=>0; public static int Min(int a,int b)=>0; public static float Clamp(float v,float a,float b)=>0; public static float Clamp01(float v)=>0; public static float Lerp(float a,float b,float t)=>0; public static float MoveTowards(float a,float b,float d)=>0; public static int CeilToInt(float v)=>0; }
 public static class Time { public static float deltaTime,time,unscaledTime,timeScale; }
 public static class Application { public static int targetFrameRate; }
 public static class Debug { public static void LogError(string s){} public static void LogWarning(string s){} }
 public enum PrimitiveType { Cube, Sphere, Capsule, Cylinder }
 public class Shader:Object { public bool isSupported; }
 public class Material:Object { public Material(Shader s){} public void SetColor(string n,Color c){} }
 public class Renderer:Component { public Material sharedMaterial; }
 public class MeshRenderer:Renderer { }
 public class MeshFilter:Component { public Mesh sharedMesh; }
 public class Mesh:Object { public Vector3[] vertices; public Color[] colors; public int[] triangles; public void RecalculateNormals(){} public void RecalculateBounds(){} }
 public class Collider:Component { }
 public class MeshCollider:Collider { public Mesh sharedMesh; }
 public class CharacterController:Collider { public float height,radius; public Vector3 center; }
 public class Camera:Behaviour { public float fieldOfView,nearClipPlane,farClipPlane; public Vector3 WorldToScreenPoint(Vector3 v)=>v; }
 public class AudioListener:Behaviour { }
 public class AudioClip:Object { public static AudioClip Create(string n,int samples,int channels,int rate,bool stream)=>new AudioClip(); public bool SetData(float[] data,int offset)=>true; }
 public class AudioSource:Behaviour { public bool playOnAwake; public float spatialBlend,volume; public void PlayOneShot(AudioClip clip){} }
 public enum LightType { Directional }
 public class Light:Behaviour { public LightType type; public Color color; public float intensity; }
 public static class RenderSettings { public static Light sun; }
 public enum CursorLockMode { None, Locked }
 public static class Cursor { public static CursorLockMode lockState; public static bool visible; }
 public enum KeyCode { Escape,E,Q,T,Tab }
 public static class Input { public static bool GetKeyDown(KeyCode k)=>false; public static bool GetKey(KeyCode k)=>false; public static bool GetMouseButton(int i)=>false; public static bool GetMouseButtonDown(int i)=>false; public static float GetAxisRaw(string s)=>0; public static void ResetInputAxes(){} }
 public static class PlayerPrefs { public static float GetFloat(string s,float d)=>d; public static int GetInt(string s,int d)=>d; public static void SetFloat(string s,float v){} public static void SetInt(string s,int v){} public static void Save(){} }
 public class Font:Object { }
 public static class Resources { public static T Load<T>(string s) where T:class => null; }
 public struct Rect { public float x,y,width,height; public Rect(float a,float b,float c,float d){x=a;y=b;width=c;height=d;} }
 public static class Screen { public static int width,height; }
 public class GUIStyleState { public Color textColor; }
 public enum FontStyle { Normal, Bold }
 public enum TextAnchor { MiddleCenter }
 public class Texture2D:Object { public static Texture2D whiteTexture=>new Texture2D(); }
 public struct Matrix4x4 { public static Matrix4x4 TRS(Vector3 p,Quaternion q,Vector3 s)=>new Matrix4x4(); }
 public class GUIStyle { public GUIStyle(GUIStyle s){} public Font font; public int fontSize; public bool wordWrap; public FontStyle fontStyle; public TextAnchor alignment; public GUIStyleState normal=new GUIStyleState(); }
 public class GUISkin { public GUIStyle label=new GUIStyle(null),button=new GUIStyle(null),textField=new GUIStyle(null); }
 public static class GUI { public static GUISkin skin=new GUISkin(); public static Matrix4x4 matrix; public static Color color,backgroundColor; public static void DrawTexture(Rect r,Texture2D t){} public static void Box(Rect r,string s){} public static void Label(Rect r,string s,GUIStyle style){} public static bool Button(Rect r,string s,GUIStyle style)=>false; public static string TextField(Rect r,string s,int max)=>s; public static string TextField(Rect r,string s,int max,GUIStyle style)=>s; }
}
namespace UnityEngine.Rendering
{
 public static class GraphicsSettings { public static UnityEngine.Object currentRenderPipeline; }
 public class Volume:UnityEngine.Behaviour { public bool isGlobal; public VolumeProfile profile; }
 public class VolumeProfile:UnityEngine.ScriptableObject { public T Add<T>(bool active) where T:new()=>new T(); }
 public class Parameter<T> { public void Override(T v){} }
}
namespace UnityEngine.Rendering.HighDefinition
{
 using UnityEngine.Rendering;
 public class HDRenderPipelineAsset:UnityEngine.Object { }
 public class HDAdditionalCameraData:UnityEngine.Behaviour { }
 public enum SkyType { Gradient }
 public enum ExposureMode { Fixed }
 public enum TonemappingMode { ACES }
 public class VisualEnvironment { public Parameter<int> skyType=new Parameter<int>(); }
 public class GradientSky { public Parameter<UnityEngine.Color> top=new Parameter<UnityEngine.Color>(),middle=new Parameter<UnityEngine.Color>(),bottom=new Parameter<UnityEngine.Color>(); public Parameter<float> gradientDiffusion=new Parameter<float>(); }
 public class Exposure { public Parameter<ExposureMode> mode=new Parameter<ExposureMode>(); public Parameter<float> fixedExposure=new Parameter<float>(); }
 public class Bloom { public Parameter<float> intensity=new Parameter<float>(),threshold=new Parameter<float>(),scatter=new Parameter<float>(); }
 public class Tonemapping { public Parameter<TonemappingMode> mode=new Parameter<TonemappingMode>(); }
}
namespace Canyon { public class ExplorerController:UnityEngine.MonoBehaviour { public UnityEngine.Transform view; public UnityEngine.Material trailMaterial; } }
