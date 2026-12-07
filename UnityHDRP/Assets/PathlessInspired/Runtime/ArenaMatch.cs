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
    public sealed partial class ArenaMatch : MonoBehaviour
    {
        public const float Scale = .04f;
        static ArenaMatch active;
        public static ArenaMatch Active => active;
        bool initialized;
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
        GameObject previewObject, previewPodium;
        Material[] bodyMaterials;
        Material skinMaterial, darkMaterial, lightMaterial, accentMaterial;
        int botCount = 5;
        Material projectileMaterial, pulseMaterial;
        ArenaAudio audioFeedback;
        Font font;
        GUIStyle text, title, button;
        string[] characterIds = { "arthur", "herman", "fog", "mytya", "spider" };
        string[] characterNames = { "Артур", "Герман", "Фог", "Мытя", "Паучность" };
        int selectedCharacter, selectedMap;
        string nickname = "Игрок";
        string lobbyError;
        bool inMatch, ended, secondary, ability, ultimate, taunt;
        float accumulator;
        const float Tick = 1f / 60f;
        void Awake()
        {
            // OnGUI is global: two live controllers draw two independent interfaces over each other.
            if (active && active != this)
            {
                enabled = false;
                Debug.LogWarning("Mellstroynost: removed a duplicate ArenaMatch component.");
                Destroy(this);
                return;
            }
            active = this;
        }
        public void Initialize(CanyonScene owner)
        {
            if (active != this || initialized) return;
            scene = owner;
            audioFeedback = gameObject.AddComponent<ArenaAudio>();
            LoadPreferences();
            font = Resources.Load<Font>("Fonts/DejaVuSans"); Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            bodyMaterials = new[] {
                scene.FighterPaint(new Color(.62f, .26f, .18f)), scene.FighterPaint(new Color(.27f, .37f, .57f)),
                scene.FighterPaint(new Color(.40f, .46f, .51f)), scene.FighterPaint(new Color(.31f, .58f, .56f)),
                scene.FighterPaint(new Color(.21f, .22f, .24f)) };
            skinMaterial = scene.FighterPaint(new Color(.83f, .62f, .48f));
            darkMaterial = scene.FighterPaint(new Color(.16f, .17f, .20f));
            lightMaterial = scene.FighterPaint(new Color(.86f, .79f, .58f));
            accentMaterial = scene.FighterPaint(new Color(.35f, .34f, .29f));
            var preview = maps.Get("bird"); scene.BuildArena(preview);
            var camObject = new GameObject("Menu preview camera"); menuCamera = camObject.AddComponent<Camera>();
            menuCamera.fieldOfView = 58; menuCamera.farClipPlane = 400; camObject.AddComponent<HDAdditionalCameraData>();
            menuCamera.transform.position = new Vector3(preview.Width * Scale * .5f, 1.45f, 6);
            menuCamera.transform.LookAt(new Vector3(preview.Width * Scale * .5f, 1.05f, 9));
            previewPodium = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            previewPodium.name = "Lobby platform"; previewPodium.transform.position = new Vector3(preview.Width * Scale * .5f, .03f, 9);
            previewPodium.transform.localScale = new Vector3(2.3f, .04f, 2.3f);
            previewPodium.GetComponent<Renderer>().sharedMaterial = scene.FighterPaint(new Color(.20f, .75f, .84f));
            var podiumCollider = previewPodium.GetComponent<Collider>(); if (podiumCollider) Destroy(podiumCollider);
            RefreshPreview();
            initialized = true;
        }
        void Begin()
        {
            CleanMatch(false);
            arena = maps.All.ElementAt(selectedMap); scene.BuildArena(arena);
            world = new World(arena); rig = new ThirdPersonRig();
            string name = string.IsNullOrWhiteSpace(nickname) ? "Игрок" : nickname.Trim();
            lobbyError = null;
            if (teamMode)
            {
                try { StartTeamBattle(name); }
                catch (System.ArgumentException e) { MatchStartError(e); return; }
                catch (System.InvalidOperationException e) { MatchStartError(e); return; }
            }
            else
            {
                player = characters.Create(characterIds[selectedCharacter], name, 0, arena.Spawns[0]); world.Add(player);
                for (int i = 1; i <= botCount; i++)
                {
                    NVector2 spawn = i < arena.Spawns.Count ? arena.Spawns[i] : arena.Spawns[0] + new NVector2(120, 0);
                    var bot = characters.Create(characterIds[(selectedCharacter + i) % characterIds.Length], "Бот " + i, i, spawn); world.Add(bot);
                }
            }
            world.Damaged += OnDamage;
            world.AbilityUsed += OnAbility;
            rig.Reset(player.Position, arena);
            if (menuCamera) menuCamera.gameObject.SetActive(false);
            if (previewObject) previewObject.SetActive(false);
            if (previewPodium) previewPodium.SetActive(false);
            var go = new GameObject("Battle camera"); go.tag = "MainCamera"; battleCamera = go.AddComponent<Camera>();
            battleCamera.fieldOfView = 60; battleCamera.nearClipPlane = .08f; battleCamera.farClipPlane = 400;
            go.AddComponent<AudioListener>(); go.AddComponent<HDAdditionalCameraData>();
            projectileMaterial = scene.FighterPaint(new Color(.55f, .86f, 1f));
            pulseMaterial = scene.FighterPaint(new Color(1f, .52f, .12f));
            SyncFighters(); accumulator = 0; secondary = ability = ultimate = taunt = false; ended = false; inMatch = true;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; UpdateCamera();
        }
        void MatchStartError(System.Exception error)
        {
            Debug.LogError("Cannot start team match: " + error.Message);
            CleanMatch(false);
            scene.BuildArena(maps.Get("bird"));
            lobbyError = "Не удалось начать матч. Проверь настройки и карту.";
        }
        void Update()
        {
            if (!initialized || active != this || !inMatch) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (ended) CleanMatch();
                else if (pauseState.ConfirmExit) pauseState.CancelExit();
                else if (pauseState.Paused) ResumeMatch();
                else PauseMatch();
                return;
            }
            if (ended || pauseState.Paused) return;
            if (waitForMouseRelease && !Input.GetMouseButton(0) && !Input.GetMouseButton(1)) waitForMouseRelease = false;
            if (skipNextLook) skipNextLook = false;
            else UnityThirdPersonInput.Look(rig, Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"), lookSensitivity, invertX, invertY);
            rig.UpdatePosition(player.Position, arena);
            secondary |= !waitForMouseRelease && Input.GetMouseButtonDown(1); ability |= Input.GetKeyDown(KeyCode.E); ultimate |= Input.GetKeyDown(KeyCode.Q); taunt |= Input.GetKeyDown(KeyCode.T);
            accumulator = Mathf.Min(accumulator + Time.deltaTime, .2f);
            while (accumulator >= Tick)
            {
                var commands = new Dictionary<int, FighterInput>();
                var move = UnityThirdPersonInput.Movement(rig, Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
                commands[player.Id] = new FighterInput(move, rig.Aim(arena), !waitForMouseRelease && Input.GetMouseButton(0), secondary, ability, ultimate, taunt);
                foreach (var f in world.Fighters) if (f != player && f.OwnerId == 0 && f.IsAlive) commands[f.Id] = teamMode ? TeamBotInput(f) : world.BotInput(f);
                if (teamMode) foreach (var f in world.Fighters)
                    if (commands.TryGetValue(f.Id, out var command))
                    {
                        TeamHeroRules.ApplySpawnInput(f, command);
                        commands[f.Id] = GateUltimate(f, command);
                    }
                secondary = ability = ultimate = taunt = false;
                world.Update(Tick, commands); accumulator -= Tick;
                foreach (var f in world.Fighters)
                {
                    float previous; lastPrimary.TryGetValue(f.Id, out previous);
                    float current = f.Cooldown(AbilitySlot.Primary);
                    if (current > previous + Tick && views.TryGetValue(f.Id, out var view)) { view.Attack(); if (f == player) audioFeedback.Attack(); }
                    lastPrimary[f.Id] = current;
                }
                if (teamMode) { StepTeamBattle(Tick); if (ended) break; }
                if (!teamMode && (!player.IsAlive || world.Fighters.Count(f => f.OwnerId == 0 && f.IsAlive) <= 1))
                { ended = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; break; }
            }
            SyncFighters(); SyncEffects(); scene.UpdateHazards(world.MapRuntime, world.Time);
        }
        void LateUpdate() { if (inMatch && player != null && battleCamera != null) UpdateCamera(); }
        void UpdateCamera()
        {
            rig.UpdatePosition(player.Position, arena);
            var p = rig.Position; var d = rig.Direction;
            battleCamera.transform.position = new Vector3(p.X * Scale, p.Y * Scale, p.Z * Scale);
            battleCamera.transform.rotation = Quaternion.LookRotation(new Vector3(d.X, d.Y, d.Z), Vector3.up);
        }
        void OnDamage(DamageEvent e) { if (views.TryGetValue(e.FighterId, out var view)) view.Hit(); if (e.FighterId == player.Id) audioFeedback.Hit(); }
        void OnAbility(AbilityEvent e) { if (views.TryGetValue(e.FighterId, out var view)) view.Attack(e.Slot); if (e.FighterId == player.Id) audioFeedback.Ability(); }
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
                    view = CreateFighterView(fighter);
                    views.Add(fighter.Id, view); appearance[fighter.Id] = fighter.DisplayCharacterId;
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
        void CleanMatch(bool buildPreview = true)
        {
            bool wasPlaying = inMatch;
            ReleasePause();
            ClearTeamBattle();
            inMatch = false; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            foreach (var v in views.Values) if (v) Destroy(v.gameObject); views.Clear(); lastPrimary.Clear(); appearance.Clear();
            foreach (var p in projectiles.Values) if (p) Destroy(p); projectiles.Clear();
            foreach (var p in pulses) if (p) Destroy(p); pulses.Clear();
            if (battleCamera) Destroy(battleCamera.gameObject); world = null; player = null;
            if (wasPlaying && buildPreview && scene != null) scene.BuildArena(maps.Get("bird"));
            if (menuCamera) menuCamera.gameObject.SetActive(true);
            if (previewObject) previewObject.SetActive(true);
            if (previewPodium) previewPodium.SetActive(true);
        }
        ArenaFighterView CreateFighterView(Fighter fighter)
        {
            var go = new GameObject("Fighter " + fighter.Name); var view = go.AddComponent<ArenaFighterView>();
            int index = System.Array.IndexOf(characterIds, fighter.DisplayCharacterId);
            view.Initialize(fighter, bodyMaterials[index < 0 ? 0 : index], skinMaterial, darkMaterial, lightMaterial, accentMaterial);
            if (teamMode && (point != null || payload != null))
            {
                var marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                marker.name = "Team marker"; marker.transform.SetParent(go.transform, false);
                marker.transform.localPosition = new Vector3(0, .03f, 0);
                marker.transform.localScale = new Vector3(1.4f, .02f, 1.4f);
                marker.GetComponent<Renderer>().sharedMaterial = scene.FighterPaint(fighter.Team == 0 ? new Color(.12f, .72f, 1f) : new Color(1f, .22f, .12f));
                var collider = marker.GetComponent<Collider>(); if (collider) Destroy(collider);
            }
            return view;
        }
        void RefreshPreview()
        {
            if (previewObject) Destroy(previewObject);
            var fighter = characters.Create(characterIds[selectedCharacter], nickname, 0, NVector2.Zero);
            var view = CreateFighterView(fighter); previewObject = view.gameObject;
            previewObject.transform.position = new Vector3(maps.Get("bird").Width * Scale * .5f, .12f, 9);
            previewObject.transform.rotation = Quaternion.Euler(0, 180, 0);
        }
        void OnGUI()
        {
            if (!initialized || active != this) return;
            if (text == null)
            {
                text = new GUIStyle(GUI.skin.label) { font = font, fontSize = 18, normal = { textColor = Color.white } };
                title = new GUIStyle(text) { fontSize = 30 };
                button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 17 };
            }
            if (!inMatch) { DrawLobby(); return; }
            if (pauseState.Paused) { DrawPauseMenu(); return; }
            GUI.Box(new Rect(12, 12, 380, teamMode ? 156 : 130), "");
            GUI.Label(new Rect(25, 22, 355, 25), player.Name + "  HP: " + Mathf.CeilToInt(player.Health) + "/" + Mathf.CeilToInt(player.MaxHealth) + (player.Shield > 0 ? "  ЩИТ: " + Mathf.CeilToInt(player.Shield) : ""), text);
            GUI.Label(new Rect(25, 51, 355, 24), "ПКМ: " + player.Cooldown(AbilitySlot.Secondary).ToString("0.0") + "   E: " + player.Cooldown(AbilitySlot.Ability).ToString("0.0") + (teamMode ? "   Q откат: " : "   Q: ") + player.Cooldown(AbilitySlot.Ultimate).ToString("0.0"), text);
            GUI.Label(new Rect(25, 80, 355, 24), "WASD · мышь · ЛКМ · ПКМ · E · Q · T", text);
            float healthRatio = player.MaxHealth > 0 ? Mathf.Clamp01(player.Health / player.MaxHealth) : 0;
            float healthY = teamMode ? 144 : 116;
            DrawBar(new Rect(25, healthY, 345, 10), healthRatio, new Color(.25f, .86f, .65f));
            DrawAbilityCards();
            DrawMinimap();
            if (teamMode) DrawTeamHud();
            if (player.HasEffect(EffectKind.Blind))
            {
                Color prior = GUI.color; GUI.color = new Color(0, 0, 0, .65f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = prior;
                GUI.Label(new Rect(Screen.width / 2f - 115, 120, 270, 35), "Обзор ограничен", text);
            }
            GUI.Label(new Rect(Screen.width / 2f - 6, Screen.height / 2f - 13, 20, 25), "+", title);
            if (ended)
            {
                GUI.Box(new Rect(Screen.width / 2f - 180, Screen.height / 2f - 90, 360, 180), "");
                GUI.Label(new Rect(Screen.width / 2f - 100, Screen.height / 2f - 70, 250, 35), (teamMode ? TeamWinner == 0 : player.IsAlive) ? "Победа!" : "Поражение", title);
                if (GUI.Button(new Rect(Screen.width / 2f - 140, Screen.height / 2f - 15, 280, 40), "Реванш", button)) Begin();
                if (GUI.Button(new Rect(Screen.width / 2f - 140, Screen.height / 2f + 32, 280, 40), "В меню", button)) CleanMatch();
            }
        }
        static void DrawBar(Rect rect, float ratio, Color color)
        {
            Color old = GUI.color;
            GUI.color = new Color(.06f, .10f, .14f, .9f); GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = color; GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(ratio), rect.height), Texture2D.whiteTexture);
            GUI.color = old;
        }
        void DrawAbilityCards()
        {
            AbilitySlot[] slots = { AbilitySlot.Secondary, AbilitySlot.Ability, AbilitySlot.Ultimate };
            string[] keys = { "ПКМ", "E", "Q" };
            float left = Screen.width / 2f - 180;
            for (int i = 0; i < slots.Length; i++)
            {
                float x = left + i * 125, y = Screen.height - 88;
                GUI.Box(new Rect(x, y, 110, 70), "");
                float cooldown = player.Cooldown(slots[i]);
                string label = keys[i] + (cooldown > 0 ? "  " + cooldown.ToString("0.0") : "  ✓");
                if (teamMode && slots[i] == AbilitySlot.Ultimate)
                {
                    var charge = roster.First(s => s.Human).Ultimate;
                    label = "Q  " + charge.Charge.ToString("0") + "%";
                    DrawBar(new Rect(x + 8, y + 50, 94, 8), charge.Charge / UltimateMeter.Maximum, new Color(1f, .75f, .20f));
                }
                else
                {
                    float maximum = player.CooldownMaximum(slots[i]);
                    DrawBar(new Rect(x + 8, y + 50, 94, 8), maximum > 0 ? 1 - cooldown / maximum : 1, new Color(.25f, .78f, .95f));
                }
                GUI.Label(new Rect(x + 10, y + 12, 95, 26), label, text);
            }
        }
        void DrawMinimap()
        {
            float width = 180, height = 120, x = Screen.width - width - 20, y = 20;
            Color old = GUI.color;
            GUI.color = new Color(.03f, .08f, .12f, .8f); GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture);
            GUI.color = new Color(.52f, .58f, .61f, 1);
            foreach (var wall in arena.Walls)
            {
                var b = wall.Bounds;
                GUI.DrawTexture(new Rect(x + b.X / arena.Width * width, y + b.Y / arena.Height * height,
                    b.Width / arena.Width * width, b.Height / arena.Height * height), Texture2D.whiteTexture);
            }
            if (teamMode)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(x + pointPosition.X / arena.Width * width - 4, y + pointPosition.Y / arena.Height * height - 4, 8, 8), Texture2D.whiteTexture);
            }
            foreach (var f in world.Fighters)
            {
                if (!f.IsAlive) continue;
                GUI.color = f == player || (teamMode && f.Team == player.Team) ? new Color(.25f, .85f, 1, 1) : new Color(1, .35f, .20f, 1);
                GUI.DrawTexture(new Rect(x + f.Position.X / arena.Width * width - 3, y + f.Position.Y / arena.Height * height - 3, 6, 6), Texture2D.whiteTexture);
            }
            GUI.color = old;
        }
        void OnDestroy()
        {
            // A duplicate must never clean up the active controller's state or pause clock.
            if (active != this) return;
            active = null;
            CleanMatch(false);
            if (menuCamera) Destroy(menuCamera.gameObject);
            if (previewObject) Destroy(previewObject);
            if (previewPodium) Destroy(previewPodium);
            if (audioFeedback) Destroy(audioFeedback);
        }
    }
}
