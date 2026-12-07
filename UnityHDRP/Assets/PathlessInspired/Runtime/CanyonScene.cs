using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Canyon
{
    /// <summary>Builds a reproducible, self-contained exploration slice once at scene load.</summary>
    public sealed class CanyonScene : MonoBehaviour
    {
        static CanyonScene active;
        public Shader paintedShader;
        public Shader emberShader;
        public ControlPointConfig controlPointSettings = new ControlPointConfig();
        public TeamHeroConfig teamHeroSettings = new TeamHeroConfig();
        public TeamBotConfig teamBotSettings = new TeamBotConfig();
        public PayloadConfig payloadSettings = new PayloadConfig();
        Material rock, earth, darkRock, wood, foliage, autumn, snow, white, black, gold, flame;
        Transform world;
        readonly System.Collections.Generic.List<Material> materials = new System.Collections.Generic.List<Material>();
        readonly System.Collections.Generic.Dictionary<Color, Material> paintCache = new System.Collections.Generic.Dictionary<Color, Material>();
        readonly System.Collections.Generic.List<Mesh> landscapeMeshes = new System.Collections.Generic.List<Mesh>();
        GameObject[] hazardMarkers;
        VolumeProfile atmosphereProfile;
        string startupError;
        GUIStyle errorStyle;

        void Awake()
        {
            if (active && active != this)
            {
                enabled = false;
                Debug.LogWarning("Mellstroynost: disabled a duplicate CanyonScene bootstrap.");
                return;
            }
            active = this;
        }
        void Start()
        {
            if (active != this) return;
            if (!(GraphicsSettings.currentRenderPipeline is HDRenderPipelineAsset))
            { StartupError("HDRP не активен. Останови Play и выбери Mellstroynost → Create HDRP canyon scene."); return; }
            if (!paintedShader || !emberShader)
            { StartupError("Шейдеры не назначены. Останови Play и заново создай сцену через меню Mellstroynost."); return; }
            if (!paintedShader.isSupported || !emberShader.isSupported)
            { StartupError("Шейдер каньона не работает. Проверь ошибки в Unity Console и поддержку HDRP видеокартой."); return; }
            Application.targetFrameRate = 60;
            world = new GameObject("Generated canyon").transform;
            world.SetParent(transform, false);
            rock = Paint(new Color(.68f, .67f, .56f));
            darkRock = Paint(new Color(.48f, .56f, .55f));
            earth = Paint(new Color(.72f, .62f, .43f));
            wood = Paint(new Color(.40f, .25f, .14f));
            foliage = Paint(new Color(.30f, .46f, .25f));
            autumn = Paint(new Color(.65f, .28f, .12f));
            snow = Paint(new Color(.82f, .84f, .77f));
            white = Paint(new Color(.95f, .92f, .80f));
            black = Paint(new Color(.12f, .15f, .15f));
            gold = Paint(new Color(.94f, .62f, .22f));
            flame = new Material(emberShader); flame.SetColor("_Tint", new Color(4.5f, 1.15f, .16f, .75f)); materials.Add(flame);
            Atmosphere();
            var match = ArenaMatch.Active;
            if (!match) match = gameObject.AddComponent<ArenaMatch>();
            match.enabled = true;
            match.scene = this;
            match.controlPointSettings = controlPointSettings;
            match.teamHeroSettings = teamHeroSettings;
            match.teamBotSettings = teamBotSettings;
            match.payloadSettings = payloadSettings;
            match.Initialize(this);
        }
        void StartupError(string message)
        {
            startupError = message;
            Debug.LogError("Mellstroynost: " + message);
        }
        void OnGUI()
        {
            if (active != this || string.IsNullOrEmpty(startupError)) return;
            if (errorStyle == null)
                errorStyle = new GUIStyle(GUI.skin.label) { font = Resources.Load<Font>("Fonts/DejaVuSans"), fontSize = 18, wordWrap = true, normal = { textColor = Color.white } };
            float width = Mathf.Min(760, Screen.width - 40);
            GUI.Box(new Rect(20, 20, width, 140), "");
            GUI.Label(new Rect(35, 35, width - 30, 110), startupError, errorStyle);
        }
        Material Paint(Color color)
        {
            if (paintCache.TryGetValue(color, out var cached)) return cached;
            var m = new Material(paintedShader); m.SetColor("_BaseColor", color); materials.Add(m); paintCache[color] = m; return m;
        }
        void Atmosphere()
        {
            var v = new GameObject("Global HDRP atmosphere").AddComponent<Volume>(); v.transform.parent = world; v.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>(); atmosphereProfile = profile; v.profile = profile;
            var visual = profile.Add<VisualEnvironment>(true); visual.skyType.Override((int)SkyType.Gradient);
            var sky = profile.Add<GradientSky>(true);
            sky.top.Override(new Color(.10f, .31f, .74f)); sky.middle.Override(new Color(.42f, .67f, .89f)); sky.bottom.Override(new Color(.94f, .85f, .67f)); sky.gradientDiffusion.Override(1.1f);
            var exposure = profile.Add<Exposure>(true); exposure.mode.Override(ExposureMode.Fixed); exposure.fixedExposure.Override(0f);
            var bloom = profile.Add<Bloom>(true); bloom.intensity.Override(.25f); bloom.threshold.Override(1f); bloom.scatter.Override(.68f);
            var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
            var sunObject = new GameObject("Golden hour sun"); sunObject.transform.parent = world;
            var sun = sunObject.AddComponent<Light>(); sun.type = LightType.Directional; sun.color = new Color(1f, .79f, .52f); sun.intensity = 1f;
            sunObject.transform.rotation = Quaternion.LookRotation(new Vector3(.55f, -.78f, .32f)); RenderSettings.sun = sun;
        }
        GameObject Shape(string name, PrimitiveType type, Vector3 position, Vector3 scale, Material mat, bool collider = false, Transform parent = null)
        {
            var o = GameObject.CreatePrimitive(type); o.name = name; o.transform.SetParent(parent ? parent : world, false);
            o.transform.localPosition = position; o.transform.localScale = scale; o.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) { var c = o.GetComponent<Collider>(); if (c) Destroy(c); }
            return o;
        }
        void Landscape()
        {
            Shape("Valley floor", PrimitiveType.Cube, new Vector3(0, -1, 24), new Vector3(85, 2, 180), earth, true);
            // Broad weathered formations: seeded, repeatable geometry and colors; generated once, not each frame.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 15; i++)
                {
                    float z = -53 + i * 11.2f;
                    float inner = 14 + 3 * Mathf.Sin(i * 1.4f);
                    Vector3 p = new Vector3(side * inner, -1, z);
                    Rock("Canyon wall", p, new Vector3(8 + (i % 3), 20 + (i % 4) * 3, 10), 200 + i * 7 + side, rock, true);
                    Rock("Outer ridge", new Vector3(side * (29 + (i % 2) * 4), -1, z + 4), new Vector3(13, 28 + (i % 3) * 4, 13), 500 + i * 11 + side, darkRock, false);
                }
            }
            for (int i = 0; i < 7; i++) Rock("Distant mountain", new Vector3((i - 3) * 24, -1, 138 + (i % 2) * 15), new Vector3(21, 38 + (i % 3) * 9, 18), i + 720, darkRock, false);
            for (int i = 0; i < 28; i++)
            {
                float z = -40 + (i * 17 % 120); float side = (i % 2 == 0 ? -1 : 1);
                Rock("Valley boulder", new Vector3(side * (8 + i % 6), -.15f, z), new Vector3(1.0f + i % 3 * .4f, 1.0f + i % 4 * .7f, 1.5f), 800 + i, i % 3 == 0 ? darkRock : rock, false);
            }
            // Stylized clouds: thin luminous forms high in the distance, with no dynamic simulation cost.
            for (int i = 0; i < 9; i++)
            {
                var cloud = Shape("Cloud", PrimitiveType.Sphere, new Vector3((i - 4) * 19, 65 + (i % 3) * 4, 125 + (i % 2) * 15), new Vector3(19 + (i % 3) * 4, 3.2f, 3.0f), white);
                cloud.transform.Rotate(0, 0, (i % 3 - 1) * 3);
            }
        }
        void Rock(string name, Vector3 pos, Vector3 size, int seed, Material mat, bool solid)
        {
            var obj = new GameObject(name); obj.transform.SetParent(world, false); obj.transform.localPosition = pos;
            var mesh = RockMesh(size, seed); landscapeMeshes.Add(mesh); obj.AddComponent<MeshFilter>().sharedMesh = mesh; obj.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (solid) obj.AddComponent<MeshCollider>().sharedMesh = mesh;
        }
        static Mesh RockMesh(Vector3 size, int seed)
        {
            const int sides = 12, rings = 6;
            var random = new System.Random(seed);
            var verts = new Vector3[(rings + 1) * (sides + 1)]; var colors = new Color[verts.Length];
            float[] angular = new float[sides]; for (int j = 0; j < sides; j++) angular[j] = .78f + (float)random.NextDouble() * .44f;
            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float profile = r == rings ? .08f : Mathf.Lerp(1f, .68f, t) * (r == 0 ? .83f : 1f);
                float lean = Mathf.Sin(seed * .7f) * t * size.x * .19f;
                for (int j = 0; j <= sides; j++)
                {
                    int k = j % sides; float angle = k * Mathf.PI * 2 / sides;
                    float ripple = 1 + .10f * Mathf.Sin(k * 3.1f + r * 2.3f + seed);
                    int n = r * (sides + 1) + j;
                    verts[n] = new Vector3(Mathf.Cos(angle) * size.x * profile * angular[k] * ripple + lean, t * size.y, Mathf.Sin(angle) * size.z * profile * angular[k] * ripple);
                    float tint = .88f + .12f * Mathf.Sin(k * 2.7f + seed * .2f + r * .9f);
                    colors[n] = new Color(tint, tint, tint, 1);
                }
            }
            var triangles = new int[rings * sides * 6]; int index = 0;
            for (int r = 0; r < rings; r++) for (int j = 0; j < sides; j++)
            {
                int a = r * (sides + 1) + j, b = a + 1, c = a + sides + 1, d = c + 1;
                triangles[index++] = a; triangles[index++] = c; triangles[index++] = b;
                triangles[index++] = b; triangles[index++] = c; triangles[index++] = d;
            }
            var mesh = new Mesh { name = "Sculpted rock" }; mesh.vertices = verts; mesh.colors = colors; mesh.triangles = triangles; mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }
        // Build the authored arena at 1 Unity unit = 25 simulation units.
        // Scenic rocks stay outside the playable rectangle; only authored walls collide in the simulation.
        public void BuildArena(MellstroynostGame.Game.Maps.ArenaDefinition map)
        {
            if (battleRoot) Destroy(battleRoot.gameObject);
            foreach (var mesh in landscapeMeshes) if (mesh) Destroy(mesh);
            landscapeMeshes.Clear();
            hazardMarkers = new GameObject[map.Hazards.Count];
            battleRoot = new GameObject("Battle environment").transform;
            battleRoot.SetParent(world, false);
            float w = map.Width * ArenaMatch.Scale, h = map.Height * ArenaMatch.Scale;
            var ground = map.Palette.Ground;
            var groundColor = Color.Lerp(new Color(ground.R / 255f, ground.G / 255f, ground.B / 255f), new Color(.72f, .62f, .43f), .5f);
            GameObject floor = Shape("Arena floor", PrimitiveType.Cube, new Vector3(w / 2, -.6f, h / 2), new Vector3(w, 1.2f, h), Paint(groundColor));
            floor.transform.SetParent(battleRoot, true);
            foreach (var wall in map.Walls)
            {
                var b = wall.Bounds;
                var wallObject = Shape("Collidable cover", PrimitiveType.Cube,
                    new Vector3((b.X + b.Width / 2) * ArenaMatch.Scale, 2.1f, (b.Y + b.Height / 2) * ArenaMatch.Scale),
                    new Vector3(b.Width * ArenaMatch.Scale, 4.2f, b.Height * ArenaMatch.Scale), rock, true);
                wallObject.transform.SetParent(battleRoot, true);
            }
            // Decorative cliffs frame the arena without changing authored routes or collisions.
            for (int side = 0; side < 4; side++)
            {
                float length = side < 2 ? w : h; int count = Mathf.CeilToInt(length / 12f) + 1;
                for (int i = 0; i < count; i++)
                {
                    float along = i * length / Mathf.Max(1, count - 1);
                    Vector3 p = side == 0 ? new Vector3(along, -1, -10) : side == 1 ? new Vector3(along, -1, h + 10) :
                        side == 2 ? new Vector3(-10, -1, along) : new Vector3(w + 10, -1, along);
                    int before = world.childCount;
                    Rock("Arena cliff", p, new Vector3(8, 19 + (i % 4) * 3, 8), side * 100 + i * 17 + 33, i % 3 == 0 ? darkRock : rock, false);
                    world.GetChild(before).SetParent(battleRoot, true);
                }
            }
            for (int i = 0; i < map.Hazards.Count; i++)
            {
                var hazard = map.Hazards[i];
                if (hazard.Kind == MellstroynostGame.Game.Maps.HazardKind.EdgeFog) continue;
                Color hc = hazard.Kind == MellstroynostGame.Game.Maps.HazardKind.Heal ? new Color(.28f, .65f, .38f) : new Color(.78f, .42f, .18f);
                var marker = Shape("Hazard " + hazard.Kind, PrimitiveType.Cylinder, new Vector3(hazard.Center.X * ArenaMatch.Scale, .015f, hazard.Center.Y * ArenaMatch.Scale),
                    new Vector3(hazard.Radius * ArenaMatch.Scale * 2, .015f, hazard.Radius * ArenaMatch.Scale * 2), Paint(hc));
                marker.transform.SetParent(battleRoot, true);
                hazardMarkers[i] = marker;
            }
        }
        public void UpdateHazards(MellstroynostGame.Game.Maps.ArenaRuntime runtime, float time)
        {
            if (runtime == null || hazardMarkers == null) return;
            for (int i = 0; i < hazardMarkers.Length; i++)
            {
                var marker = hazardMarkers[i]; if (!marker) continue;
                var hazard = runtime.Definition.Hazards[i];
                bool pickup = hazard.Kind == MellstroynostGame.Game.Maps.HazardKind.Money || hazard.Kind == MellstroynostGame.Game.Maps.HazardKind.Heal;
                marker.SetActive(!pickup || runtime.IsPickupAvailable(i, time));
                if (!pickup)
                {
                    bool active = MellstroynostGame.Game.Maps.ArenaRuntime.IsActive(hazard, time);
                    bool warning = MellstroynostGame.Game.Maps.ArenaRuntime.IsWarning(hazard, time);
                    bool beneficial = hazard.Kind == MellstroynostGame.Game.Maps.HazardKind.Neon || hazard.Kind == MellstroynostGame.Game.Maps.HazardKind.Dance || hazard.Kind == MellstroynostGame.Game.Maps.HazardKind.Asphalt || hazard.Kind == MellstroynostGame.Game.Maps.HazardKind.HighGround;
                    bool slippery = hazard.Kind == MellstroynostGame.Game.Maps.HazardKind.Soap || hazard.Kind == MellstroynostGame.Game.Maps.HazardKind.Ice || hazard.Kind == MellstroynostGame.Game.Maps.HazardKind.Web;
                    Color on = beneficial ? new Color(.25f, .65f, .8f) : slippery ? new Color(.58f, .75f, .8f) : new Color(.82f, .35f, .12f);
                    marker.GetComponent<Renderer>().sharedMaterial = Paint(warning ? new Color(.95f, .7f, .2f) : active ? on : new Color(.36f, .36f, .35f));
                }
            }
        }
        Transform battleRoot;
        public Material FighterPaint(Color color) { return Paint(color); }
        public Material TrailMaterial { get { return flame; } }
        void Structures()
        {
            // Exactly one cabin and one perched eagle.
            Vector3 cabin = new Vector3(-11, 0, 24);
            Shape("Cabin", PrimitiveType.Cube, cabin + new Vector3(0, 2, 0), new Vector3(5, 4, 4), wood);
            var roof = Shape("Roof left", PrimitiveType.Cube, cabin + new Vector3(-1.2f, 4.45f, 0), new Vector3(3.4f, .25f, 5), darkRock); roof.transform.rotation = Quaternion.Euler(0, 0, 27);
            roof = Shape("Roof right", PrimitiveType.Cube, cabin + new Vector3(1.2f, 4.45f, 0), new Vector3(3.4f, .25f, 5), darkRock); roof.transform.rotation = Quaternion.Euler(0, 0, -27);
            Shape("Door", PrimitiveType.Cube, cabin + new Vector3(.8f, 1.1f, -2.02f), new Vector3(1.1f, 2.2f, .06f), black);
            Shape("Window", PrimitiveType.Cube, cabin + new Vector3(-1.1f, 2.5f, -2.03f), new Vector3(.9f, .9f, .06f), gold);
            for (int i = 0; i < 12; i++)
            {
                float side = i % 2 == 0 ? 1 : -1;
                float z = -32 + i * 8.5f;
                Tree(new Vector3(side * (8.5f + i % 3), 0, z), i % 3 == 0 ? autumn : foliage, .7f + (i % 3) * .13f);
            }
            Rock("Eagle perch", new Vector3(-7, -.5f, -35), new Vector3(3, 3, 2.8f), 1331, rock, false);
            Eagle(new Vector3(-7, 2.5f, -35));
        }
        void Tree(Vector3 p, Material leaves, float s)
        {
            Shape("Tree trunk", PrimitiveType.Cylinder, p + new Vector3(0, 1.7f * s, 0), new Vector3(.32f * s, 1.7f * s, .32f * s), wood);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2 / 5;
                Shape("Canopy", PrimitiveType.Sphere, p + new Vector3(Mathf.Cos(a) * s, (3.4f + .4f * (i % 2)) * s, Mathf.Sin(a) * s), new Vector3(2.0f, 1.7f, 1.7f) * s, leaves);
            }
        }
        void Eagle(Vector3 p)
        {
            Shape("Eagle body", PrimitiveType.Sphere, p + Vector3.up * .55f, new Vector3(.55f, .95f, .65f), black);
            Shape("Eagle white head", PrimitiveType.Sphere, p + new Vector3(0, 1.15f, -.12f), new Vector3(.37f, .38f, .38f), white);
            Shape("Eagle beak", PrimitiveType.Sphere, p + new Vector3(0, 1.11f, -.33f), new Vector3(.18f, .12f, .25f), gold);
            Shape("Eagle left wing", PrimitiveType.Sphere, p + new Vector3(-.25f, .58f, .12f), new Vector3(.2f, .72f, .55f), black);
            Shape("Eagle right wing", PrimitiveType.Sphere, p + new Vector3(.25f, .58f, .12f), new Vector3(.2f, .72f, .55f), black);
        }
        void Player()
        {
            var player = new GameObject("Explorer"); player.transform.SetParent(world, false); player.transform.position = new Vector3(0, .05f, -48);
            var controller = player.AddComponent<CharacterController>(); controller.height = 1.9f; controller.radius = .35f; controller.center = new Vector3(0, .95f, 0);
            Shape("Explorer body", PrimitiveType.Capsule, new Vector3(0, 1.05f, 0), new Vector3(.6f, .6f, .35f), autumn, false, player.transform);
            Shape("Explorer head", PrimitiveType.Sphere, new Vector3(0, 1.75f, 0), Vector3.one * .38f, gold, false, player.transform);
            var cameraObject = new GameObject("Third person camera"); cameraObject.tag = "MainCamera";
            var cam = cameraObject.AddComponent<Camera>(); cam.fieldOfView = 64; cam.nearClipPlane = .1f; cam.farClipPlane = 400; cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<HDAdditionalCameraData>();
            var movement = player.AddComponent<ExplorerController>(); movement.view = cam.transform; movement.trailMaterial = flame;
        }
        void OnDestroy()
        {
            if (active != this) return;
            active = null;
            var match = ArenaMatch.Active;
            if (match && match.scene == this) Destroy(match);
            if (world) Destroy(world.gameObject);
            if (atmosphereProfile) Destroy(atmosphereProfile);
            foreach (var m in materials) if (m) Destroy(m);
            foreach (var mesh in landscapeMeshes) if (mesh) Destroy(mesh);
        }
    }
}
