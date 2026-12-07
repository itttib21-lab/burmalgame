using System.Collections.Generic;
using System.Linq;
using MellstroynostGame.Game;
using MellstroynostGame.Game.Characters;
using MellstroynostGame.Game.Maps;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using NVector2 = System.Numerics.Vector2;

namespace Canyon
{
    /// <summary>Local Unity presentation of the shared, fixed-step battle simulation.</summary>
    public sealed class ArenaMatch : MonoBehaviour
    {
        public const float Scale = .04f;
        public CanyonScene scene;
        readonly CharacterRegistry characters = CharacterRegistry.CreateDefault();
        readonly ArenaRegistry maps = ArenaRegistry.CreateDefault();
        readonly Dictionary<int, ArenaFighterView> views = new Dictionary<int, ArenaFighterView>();
        readonly Dictionary<int, GameObject> projectiles = new Dictionary<int, GameObject>();
        readonly Dictionary<int, float> lastPrimary = new Dictionary<int, float>();
        readonly Dictionary<int, string> appearance = new Dictionary<int, string>();
        readonly List<GameObject> pulses = new List<GameObject>();
        World world;
        Fighter player;
        ArenaDefinition arena;
        ThirdPersonRig rig;
        Camera battleCamera, menuCamera;
        Material projectileMaterial, pulseMaterial;
        Font font;
        GUIStyle text, title, button;
        string[] characterIds = { "arthur", "herman", "fog", "mytya", "spider" };
        string[] characterNames = { "Артур", "Герман", "Фог", "Мытя", "Паучность" };
        int selectedCharacter, selectedMap;
        string nickname = "Игрок";
        bool inMatch, ended, secondary, ability, ultimate, taunt;
        float accumulator;
        const float Tick = 1f / 60f;
        void Start()
        {
            font = Resources.Load<Font>("Fonts/DejaVuSans"); Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            var preview = maps.Get("bird"); scene.BuildArena(preview);
            var camObject = new GameObject("Menu preview camera"); menuCamera = camObject.AddComponent<Camera>();
            menuCamera.fieldOfView = 58; menuCamera.farClipPlane = 400; camObject.AddComponent<HDAdditionalCameraData>();
            menuCamera.transform.position = new Vector3(preview.Width * Scale * .2f, 8, -10);
            menuCamera.transform.LookAt(new Vector3(preview.Width * Scale * .55f, 4, preview.Height * Scale * .55f));
        }
        void Begin()
        {
            CleanMatch();
            arena = maps.All.ElementAt(selectedMap); scene.BuildArena(arena);
            world = new World(arena); rig = new ThirdPersonRig();
            string name = string.IsNullOrWhiteSpace(nickname) ? "Игрок" : nickname.Trim();
            player = characters.Create(characterIds[selectedCharacter], name, 0, arena.Spawns[0]); world.Add(player);
            for (int i = 1; i < 6; i++)
            {
                NVector2 spawn = i < arena.Spawns.Count ? arena.Spawns[i] : arena.Spawns[0] + new NVector2(120, 0);
                var bot = characters.Create(characterIds[(selectedCharacter + i) % characterIds.Length], "Бот " + i, i, spawn); world.Add(bot);
            }
            world.Damaged += OnDamage;
            world.AbilityUsed += OnAbility;
            rig.Reset(player.Position, arena);
            if (menuCamera) menuCamera.gameObject.SetActive(false);
            var go = new GameObject("Battle camera"); go.tag = "MainCamera"; battleCamera = go.AddComponent<Camera>();
            battleCamera.fieldOfView = 60; battleCamera.nearClipPlane = .08f; battleCamera.farClipPlane = 400;
            go.AddComponent<AudioListener>(); go.AddComponent<HDAdditionalCameraData>();
            projectileMaterial = scene.FighterPaint(new Color(.55f, .86f, 1f));
            pulseMaterial = scene.FighterPaint(new Color(1f, .52f, .12f));
            SyncFighters(); accumulator = 0; secondary = ability = ultimate = taunt = false; ended = false; inMatch = true;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; UpdateCamera();
        }
        void Update()
        {
            if (!inMatch) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { CleanMatch(); return; }
            if (ended) return;
            rig.Look(new NVector2(Input.GetAxisRaw("Mouse X") * 45f, Input.GetAxisRaw("Mouse Y") * 45f));
            rig.UpdatePosition(player.Position, arena);
            secondary |= Input.GetMouseButtonDown(1); ability |= Input.GetKeyDown(KeyCode.E); ultimate |= Input.GetKeyDown(KeyCode.Q); taunt |= Input.GetKeyDown(KeyCode.T);
            accumulator = Mathf.Min(accumulator + Time.deltaTime, .2f);
            while (accumulator >= Tick)
            {
                var commands = new Dictionary<int, FighterInput>();
                var move = rig.Movement(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
                commands[player.Id] = new FighterInput(move, rig.Aim(arena), Input.GetMouseButton(0), secondary, ability, ultimate, taunt);
                foreach (var f in world.Fighters) if (f != player && f.OwnerId == 0 && f.IsAlive) commands[f.Id] = world.BotInput(f);
                secondary = ability = ultimate = taunt = false;
                world.Update(Tick, commands); accumulator -= Tick;
                foreach (var f in world.Fighters)
                {
                    float previous; lastPrimary.TryGetValue(f.Id, out previous);
                    float current = f.Cooldown(AbilitySlot.Primary);
                    if (current > previous + Tick && views.TryGetValue(f.Id, out var view)) view.Attack();
                    lastPrimary[f.Id] = current;
                }
                if (!player.IsAlive || world.Fighters.Count(f => f.OwnerId == 0 && f.IsAlive) <= 1)
                { ended = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; break; }
            }
            SyncFighters(); SyncEffects();
        }
        void LateUpdate() { if (inMatch && player != null && battleCamera != null) UpdateCamera(); }
        void UpdateCamera()
        {
            rig.UpdatePosition(player.Position, arena);
            var p = rig.Position; var d = rig.Direction;
            battleCamera.transform.position = new Vector3(p.X * Scale, p.Y * Scale, p.Z * Scale);
            battleCamera.transform.rotation = Quaternion.LookRotation(new Vector3(d.X, d.Y, d.Z), Vector3.up);
        }
        void OnDamage(DamageEvent e) { if (views.TryGetValue(e.FighterId, out var view)) view.Hit(); }
        void OnAbility(AbilityEvent e) { if (views.TryGetValue(e.FighterId, out var view)) view.Attack(e.Slot); }
        void SyncFighters()
        {
            var active = new HashSet<int>();
            foreach (var fighter in world.Fighters)
            {
                active.Add(fighter.Id);
                if (views.TryGetValue(fighter.Id, out var oldView) && appearance[fighter.Id] != fighter.DisplayCharacterId)
                { Destroy(oldView.gameObject); views.Remove(fighter.Id); }
                if (!views.TryGetValue(fighter.Id, out var view))
                {
                    var go = new GameObject("Fighter " + fighter.Name);
                    view = go.AddComponent<ArenaFighterView>();
                    Color c = fighter.DisplayCharacterId == "arthur" ? new Color(.62f, .26f, .18f) : fighter.DisplayCharacterId == "herman" ? new Color(.27f, .37f, .57f) :
                        fighter.DisplayCharacterId == "fog" ? new Color(.40f, .46f, .51f) : fighter.DisplayCharacterId == "mytya" ? new Color(.31f, .58f, .56f) : new Color(.21f, .22f, .24f);
                    view.Initialize(fighter, scene.FighterPaint(c)); views.Add(fighter.Id, view); appearance[fighter.Id] = fighter.DisplayCharacterId;
                }
                view.transform.position = new Vector3(fighter.Position.X * Scale, 0, fighter.Position.Y * Scale);
                var facing = fighter.Facing;
                if (facing.LengthSquared() > .001f) view.transform.rotation = Quaternion.Slerp(view.transform.rotation, Quaternion.LookRotation(new Vector3(facing.X, 0, facing.Y)), 1 - Mathf.Exp(-15 * Time.deltaTime));
                view.transform.localScale = Vector3.one * Mathf.Clamp(fighter.DisplayRadius / 20f, .7f, 2.2f);
            }
            foreach (int id in views.Keys.Where(id => !active.Contains(id)).ToArray()) { Destroy(views[id].gameObject); views.Remove(id); lastPrimary.Remove(id); appearance.Remove(id); }
        }
        void SyncEffects()
        {
            var active = new HashSet<int>();
            foreach (var shot in world.Projectiles)
            {
                active.Add(shot.Id);
                if (!projectiles.TryGetValue(shot.Id, out var o))
                {
                    o = GameObject.CreatePrimitive(PrimitiveType.Sphere); o.name = "Projectile";
                    var col = o.GetComponent<Collider>(); if (col) Destroy(col);
                    o.GetComponent<Renderer>().sharedMaterial = projectileMaterial; projectiles.Add(shot.Id, o);
                }
                o.transform.position = new Vector3(shot.Position.X * Scale, .8f, shot.Position.Y * Scale);
                o.transform.localScale = Vector3.one * Mathf.Max(.2f, shot.Radius * Scale * 2);
            }
            foreach (int id in projectiles.Keys.Where(id => !active.Contains(id)).ToArray()) { Destroy(projectiles[id]); projectiles.Remove(id); }
            while (pulses.Count < world.Pulses.Count)
            {
                var o = GameObject.CreatePrimitive(PrimitiveType.Cylinder); o.name = "Combat pulse";
                var col = o.GetComponent<Collider>(); if (col) Destroy(col); o.GetComponent<Renderer>().sharedMaterial = pulseMaterial; pulses.Add(o);
            }
            for (int i = 0; i < pulses.Count; i++)
            {
                pulses[i].SetActive(i < world.Pulses.Count); if (i >= world.Pulses.Count) continue;
                var pulse = world.Pulses[i]; pulses[i].transform.position = new Vector3(pulse.Position.X * Scale, .05f, pulse.Position.Y * Scale);
                float width = pulse.Radius * Scale * 2; pulses[i].transform.localScale = new Vector3(width, .025f, width);
            }
        }
        void CleanMatch()
        {
            inMatch = false; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            foreach (var v in views.Values) if (v) Destroy(v.gameObject); views.Clear(); lastPrimary.Clear(); appearance.Clear();
            foreach (var p in projectiles.Values) if (p) Destroy(p); projectiles.Clear();
            foreach (var p in pulses) if (p) Destroy(p); pulses.Clear();
            if (battleCamera) Destroy(battleCamera.gameObject); world = null; player = null;
            if (menuCamera) menuCamera.gameObject.SetActive(true);
        }
        void OnGUI()
        {
            if (text == null)
            {
                text = new GUIStyle(GUI.skin.label) { font = font, fontSize = 18, normal = { textColor = Color.white } };
                title = new GUIStyle(text) { fontSize = 30 };
                button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 17 };
            }
            if (!inMatch)
            {
                GUI.Box(new Rect(20, 20, 520, 405), "");
                GUI.Label(new Rect(40, 35, 480, 45), "МЕЛЛСТРОЙНОСТЬ · HDRP", title);
                GUI.Label(new Rect(40, 95, 130, 30), "Никнейм", text); nickname = GUI.TextField(new Rect(170, 95, 250, 30), nickname, 16);
                GUI.Label(new Rect(40, 145, 160, 30), "Боец: " + characterNames[selectedCharacter], text);
                if (GUI.Button(new Rect(295, 140, 55, 35), "<", button)) selectedCharacter = (selectedCharacter + characterIds.Length - 1) % characterIds.Length;
                if (GUI.Button(new Rect(360, 140, 55, 35), ">", button)) selectedCharacter = (selectedCharacter + 1) % characterIds.Length;
                var map = maps.All.ElementAt(selectedMap);
                GUI.Label(new Rect(40, 200, 440, 30), "Карта: " + map.Name, text);
                if (GUI.Button(new Rect(295, 235, 55, 35), "<", button)) selectedMap = (selectedMap + maps.All.Count() - 1) % maps.All.Count();
                if (GUI.Button(new Rect(360, 235, 55, 35), ">", button)) selectedMap = (selectedMap + 1) % maps.All.Count();
                if (GUI.Button(new Rect(40, 290, 375, 45), "Одиночная игра с ботами", button)) Begin();
                GUI.Label(new Rect(40, 350, 460, 50), "Сетевая игра в Unity пока не подключена", text);
                return;
            }
            GUI.Box(new Rect(12, 12, 380, 110), "");
            GUI.Label(new Rect(25, 22, 355, 25), player.Name + "  HP: " + Mathf.CeilToInt(player.Health) + "/" + Mathf.CeilToInt(player.MaxHealth), text);
            GUI.Label(new Rect(25, 51, 355, 24), "ПКМ: " + player.Cooldown(AbilitySlot.Secondary).ToString("0.0") + "   E: " + player.Cooldown(AbilitySlot.Ability).ToString("0.0") + "   Q: " + player.Cooldown(AbilitySlot.Ultimate).ToString("0.0"), text);
            GUI.Label(new Rect(25, 80, 355, 24), "WASD · мышь · ЛКМ · ПКМ · E · Q · T", text);
            GUI.Label(new Rect(Screen.width / 2f - 6, Screen.height / 2f - 13, 20, 25), "+", title);
            if (ended)
            {
                GUI.Box(new Rect(Screen.width / 2f - 180, Screen.height / 2f - 90, 360, 180), "");
                GUI.Label(new Rect(Screen.width / 2f - 100, Screen.height / 2f - 70, 250, 35), player.IsAlive ? "Победа!" : "Поражение", title);
                if (GUI.Button(new Rect(Screen.width / 2f - 140, Screen.height / 2f - 15, 280, 40), "Реванш", button)) Begin();
                if (GUI.Button(new Rect(Screen.width / 2f - 140, Screen.height / 2f + 32, 280, 40), "В меню", button)) CleanMatch();
            }
        }
        void OnDestroy() { CleanMatch(); if (menuCamera) Destroy(menuCamera.gameObject); }
    }
}
