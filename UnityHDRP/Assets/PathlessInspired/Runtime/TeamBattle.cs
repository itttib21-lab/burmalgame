using System;
using System.Collections.Generic;
using System.Linq;
using MellstroynostGame.Game;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace Canyon
{
    public sealed partial class ArenaMatch
    {
        // Copied from the scene bootstrap. Combatant stats still belong to the legacy core.
        public ControlPointConfig controlPointSettings = new ControlPointConfig();
        public TeamHeroConfig teamHeroSettings = new TeamHeroConfig();
        public PayloadConfig payloadSettings = new PayloadConfig();
        bool teamMode = true, payloadMode;
        ControlPoint point;
        Payload payload;
        NVector2 pointPosition;
        GameObject pointMarker, payloadVisual;
        float ObjectiveRadius => payloadMode ? payloadSettings.escortRadius : controlPointSettings.radius;
        int TeamWinner => payloadMode ? payload.Winner : point.Winner;
        AssistTracker assists;
        float nextAssistPrune;
        readonly List<TeamSlot> roster = new List<TeamSlot>();
        readonly List<KillNotice> killFeed = new List<KillNotice>();
        sealed class KillNotice { public string Text; public float ExpiresAt; }
        sealed class TeamSlot
        {
            public string Character, Name;
            public int Id, Team, Kills, Deaths, Assists;
            public NVector2 Spawn;
            public Fighter Fighter;
            public float RespawnAt = -1;
            public bool Human;
            public readonly UltimateMeter Ultimate = new UltimateMeter();
        }
        void StartTeamBattle(string name)
        {
            teamHeroSettings.Validate();
            controlPointSettings.Validate();
            assists = new AssistTracker(teamHeroSettings.assistWindowSeconds);
            nextAssistPrune = 0;
            NVector2 blue = arena.Spawns[0];
            NVector2 red = arena.Spawns.OrderByDescending(s => NVector2.DistanceSquared(s, blue)).First();
            if (payloadMode)
            {
                payloadSettings.Validate();
                var route = PayloadRoute.Build(world, arena, payloadSettings.cartRadius);
                if (route.Count < 2) throw new InvalidOperationException("No valid payload route on arena " + arena.Id);
                payload = new Payload(payloadSettings, route);
                blue = route[0]; red = route[route.Count - 1]; pointPosition = payload.Position;
            }
            else
            {
                point = new ControlPoint(controlPointSettings);
                // Find a navigable point even on arenas with central walls.
                pointPosition = world.FindFreePosition(new NVector2(arena.Width / 2, arena.Height / 2), 35);
            }
            for (int i = 0; i < 12; i++)
            {
                int team = i / 6, index = i % 6;
                NVector2 anchor = team == 0 ? blue : red;
                var offset = new NVector2((index % 3 - 1) * 55, (index / 3 == 0 ? -1 : 1) * 45);
                var slot = new TeamSlot { Id = i + 1, Team = team, Human = i == 0,
                    Character = characterIds[(selectedCharacter + i) % characterIds.Length],
                    Name = i == 0 ? name : "Бот " + i, Spawn = anchor + offset };
                roster.Add(slot); SpawnSlot(slot);
            }
            pointMarker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pointMarker.name = payloadMode ? "Escort zone" : "Control point";
            pointMarker.transform.position = new Vector3(pointPosition.X * Scale, .07f, pointPosition.Y * Scale);
            float diameter = ObjectiveRadius * Scale * 2;
            pointMarker.transform.localScale = new Vector3(diameter, .025f, diameter);
            pointMarker.GetComponent<Renderer>().sharedMaterial = scene.FighterPaint(new Color(.24f, .72f, .82f));
            var collider = pointMarker.GetComponent<Collider>(); if (collider) Destroy(collider);
            if (payloadMode)
            {
                payloadVisual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                payloadVisual.name = "Payload";
                payloadVisual.transform.position = new Vector3(pointPosition.X * Scale, .65f, pointPosition.Y * Scale);
                payloadVisual.transform.localScale = new Vector3(1.5f, 1.1f, 2f);
                payloadVisual.GetComponent<Renderer>().sharedMaterial = scene.FighterPaint(new Color(.94f, .62f, .22f));
                var payloadCollider = payloadVisual.GetComponent<Collider>(); if (payloadCollider) Destroy(payloadCollider);
            }
            world.Killed += OnTeamKill;
            world.DamageDealt += OnTeamDamage;
            world.AbilityUsed += OnTeamAbility;
        }
        void SpawnSlot(TeamSlot slot)
        {
            var fighter = characters.Create(slot.Character, slot.Name, slot.Team, slot.Spawn);
            world.Add(fighter); slot.Fighter = fighter; slot.RespawnAt = -1;
            fighter.AddEffect(EffectKind.SpawnProtection, teamHeroSettings.spawnProtectionSeconds);
            if (slot.Human) { player = fighter; if (rig != null) rig.Reset(player.Position, arena); }
        }
        FighterInput TeamBotInput(Fighter bot)
        {
            var action = world.BotInput(bot);
            var closest = world.EnemiesOf(bot).OrderBy(e => NVector2.DistanceSquared(e.Position, bot.Position)).FirstOrDefault();
            bool abilityRequested = bot.CharacterId == "mytya"
                ? TeamHeroRules.SupportShouldUseAbility(world, bot, teamHeroSettings) : action.Ability;
            // Fight nearby opponents, otherwise travel toward the objective using the wall-aware navigator.
            if (closest != null && NVector2.DistanceSquared(closest.Position, bot.Position) < 300 * 300 && world.HasLineOfSight(bot.Position, closest.Position))
                return new FighterInput(action.Move, action.Aim, action.Primary, action.Secondary, abilityRequested, action.Ultimate);
            var move = NVector2.DistanceSquared(bot.Position, pointPosition) > ObjectiveRadius * ObjectiveRadius * .36f
                ? world.Navigate(bot, pointPosition) : NVector2.Zero;
            return new FighterInput(move, action.Aim, action.Primary, action.Secondary, abilityRequested, action.Ultimate);
        }
        TeamSlot SlotFor(Fighter f) => roster.FirstOrDefault(s => s.Fighter == f);
        FighterInput GateUltimate(Fighter fighter, FighterInput input)
        {
            var slot = SlotFor(fighter);
            return TeamHeroRules.GateUltimate(input, slot != null ? slot.Ultimate : null);
        }
        void OnTeamDamage(Fighter attacker, Fighter victim, float amount)
        {
            var slot = roster.FirstOrDefault(s => s.Fighter.Id == (attacker.OwnerId != 0 ? attacker.OwnerId : attacker.Id));
            if (slot == null || victim.Team == slot.Team) return;
            slot.Ultimate.Add(amount * teamHeroSettings.ultimatePerDamage);
            var victimSlot = SlotFor(victim);
            if (victimSlot != null && amount > 0) assists.Record(victimSlot.Id, slot.Id, world.Time);
        }
        void OnTeamAbility(AbilityEvent e)
        {
            var slot = roster.FirstOrDefault(s => s.Fighter.Id == e.FighterId);
            if (slot == null) return;
            if (e.Slot == AbilitySlot.Ultimate) slot.Ultimate.Spend();
            if (slot.Character == "fog" && e.Slot == AbilitySlot.Ability)
                TeamHeroRules.ShieldAllies(world, slot.Fighter, teamHeroSettings);
            if (slot.Character == "mytya" && e.Slot == AbilitySlot.Ability)
                slot.Ultimate.Add(TeamHeroRules.HealAllies(world, slot.Fighter, teamHeroSettings) * teamHeroSettings.ultimatePerHealing);
        }
        void StepTeamBattle(float dt)
        {
            if (world.Time >= nextAssistPrune) { assists.Prune(world.Time); nextAssistPrune = world.Time + 1f; }
            killFeed.RemoveAll(item => item.ExpiresAt <= world.Time);
            foreach (var slot in roster)
            {
                if (slot.Fighter.IsAlive) { slot.Ultimate.Add(teamHeroSettings.ultimatePassivePerSecond * dt); continue; }
                if (slot.RespawnAt < 0) slot.RespawnAt = world.Time + controlPointSettings.respawnSeconds;
                if (world.Time >= slot.RespawnAt)
                {
                    world.Remove(slot.Fighter); SpawnSlot(slot);
                }
            }
            int blue = 0, red = 0;
            foreach (var slot in roster)
            {
                Fighter f = slot.Fighter;
                if (!TeamHeroRules.CanContest(f) || NVector2.DistanceSquared(f.Position, pointPosition) > ObjectiveRadius * ObjectiveRadius || !world.HasLineOfSight(f.Position, pointPosition)) continue;
                if (slot.Team == 0) blue++; else red++;
            }
            if (payloadMode)
            {
                payload.Step(dt, blue, red); pointPosition = payload.Position;
                if (payloadVisual) payloadVisual.transform.position = new Vector3(pointPosition.X * Scale, .65f, pointPosition.Y * Scale);
            }
            else point.Step(dt, blue, red);
            if (pointMarker)
            {
                bool contested = payloadMode ? payload.Contested : point.Contested;
                Color tint = contested ? new Color(1f, .65f, .12f) : payloadMode ? new Color(.12f, .72f, 1f) : point.Owner == 0 ? new Color(.12f, .72f, 1f) : point.Owner == 1 ? new Color(1f, .22f, .12f) : new Color(.24f, .72f, .82f);
                pointMarker.GetComponent<Renderer>().sharedMaterial = scene.FighterPaint(tint);
                pointMarker.transform.position = new Vector3(pointPosition.X * Scale, .07f, pointPosition.Y * Scale);
            }
            if (TeamWinner >= 0)
            { ended = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        }
        void OnTeamKill(KillEvent e)
        {
            var killer = roster.FirstOrDefault(s => s.Fighter.Id == e.KillerId);
            var victim = roster.FirstOrDefault(s => s.Fighter.Id == e.VictimId);
            // Summoned units are not roster eliminations and do not count toward the scoreboard.
            if (victim == null) return;
            victim.Deaths++;
            int[] credited = Array.Empty<int>();
            if (killer != null && killer.Team != victim.Team)
            {
                killer.Kills++;
                credited = assists.Resolve(victim.Id, killer.Id, world.Time);
                foreach (var id in credited)
                {
                    var teammate = roster.FirstOrDefault(s => s.Id == id && s.Team == killer.Team);
                    if (teammate != null) teammate.Assists++;
                }
            }
            else assists.Discard(victim.Id);
            killFeed.Insert(0, new KillNotice { Text = e.Killer + " → " + e.Victim + (credited.Length > 0 ? "  +" + credited.Length : ""), ExpiresAt = world.Time + 6f });
            if (killFeed.Count > 4) killFeed.RemoveAt(killFeed.Count - 1);
        }
        void DrawTeamHud()
        {
            GUI.Box(new Rect(Screen.width / 2f - 190, 12, 380, 85), "");
            if (payloadMode)
            {
                string time = payload.Overtime ? "ДОП. ВРЕМЯ" : "ВРЕМЯ " + TimeSpan.FromSeconds(payload.TimeRemaining).ToString(@"mm\:ss");
                GUI.Label(new Rect(Screen.width / 2f - 172, 18, 350, 28), "ГРУЗ " + (payload.Progress * 100).ToString("0") + "%  ·  " + time, text);
                string state = (payload.Contested ? "ОСПАРИВАЕТСЯ" : payload.Moving ? "В ДВИЖЕНИИ" : "ОЖИДАЕТ") + "  ·  РУБЕЖИ " + payload.Checkpoints + "/" + Payload.TotalCheckpoints;
                GUI.Label(new Rect(Screen.width / 2f - 170, 49, 340, 30), state, text);
            }
            else
            {
                GUI.Label(new Rect(Screen.width / 2f - 172, 18, 350, 28), "СИНИЕ " + point.Score(0).ToString("0") + "  :  " + point.Score(1).ToString("0") + " КРАСНЫЕ", text);
                string state = point.Contested ? "ТОЧКА ОСПАРИВАЕТСЯ" : point.CapturingTeam >= 0 ? "ЗАХВАТ " + (point.Progress * 100).ToString("0") + "%" : point.Owner < 0 ? "ТОЧКА НЕЙТРАЛЬНА" : point.Owner == 0 ? "ТОЧКА: СИНИЕ" : "ТОЧКА: КРАСНЫЕ";
                GUI.Label(new Rect(Screen.width / 2f - 170, 49, 340, 30), state, text);
            }
            DrawAllyStatus();
            DrawSpawnProtection();
            var human = roster.First(s => s.Human);
            GUI.Label(new Rect(25, 110, 380, 28), "Q: " + human.Ultimate.Charge.ToString("0") + "%" + (human.Ultimate.Ready ? (player.Cooldown(AbilitySlot.Ultimate) > 0 ? " ОТКАТ" : " ГОТОВО") : " ЗАРЯД"), text);
            for (int i = 0; i < killFeed.Count; i++) GUI.Label(new Rect(Screen.width - 300, 152 + i * 24, 280, 25), killFeed[i].Text, text);
            if (player.HasEffect(EffectKind.SpawnProtection))
                GUI.Label(new Rect(Screen.width / 2f - 150, Screen.height / 2f + 30, 330, 30), "ЗАЩИТА: атака или способность снимет её", text);
            if (!player.IsAlive)
            {
                var slot = roster.First(s => s.Human);
                GUI.Label(new Rect(Screen.width / 2f - 145, Screen.height / 2f + 30, 320, 30), "Возрождение: " + Math.Max(0, slot.RespawnAt - world.Time).ToString("0.0"), text);
            }
            if (Input.GetKey(KeyCode.Tab))
            {
                GUI.Box(new Rect(Screen.width / 2f - 280, 120, 560, 340), "");
                GUI.Label(new Rect(Screen.width / 2f - 250, 130, 500, 28), "КОМАНДЫ  ·  УБИЙСТВА / СМЕРТИ / ПОМОЩЬ", text);
                for (int i = 0; i < 6; i++)
                {
                    var a = roster[i]; var b = roster[i + 6];
                    GUI.Label(new Rect(Screen.width / 2f - 250, 170 + i * 42, 240, 30), a.Name + " [" + TeamHeroRules.RoleShort(TeamHeroRules.Role(a.Character)) + "]  " + a.Kills + "/" + a.Deaths + "/" + a.Assists, text);
                    GUI.Label(new Rect(Screen.width / 2f + 20, 170 + i * 42, 240, 30), b.Name + " [" + TeamHeroRules.RoleShort(TeamHeroRules.Role(b.Character)) + "]  " + b.Kills + "/" + b.Deaths + "/" + b.Assists, text);
                }
            }
        }
        void DrawAllyStatus()
        {
            foreach (var slot in roster)
            {
                Fighter f = slot.Fighter;
                if (f == player || !f.IsAlive || f.Team != player.Team || !world.HasLineOfSight(player.Position, f.Position)) continue;
                var projected = battleCamera.WorldToScreenPoint(new Vector3(f.Position.X * Scale, 2.4f, f.Position.Y * Scale));
                if (projected.z <= 0 || projected.x < 0 || projected.x > Screen.width || projected.y < 0 || projected.y > Screen.height) continue;
                float x = projected.x - 48, y = Screen.height - projected.y;
                GUI.Label(new Rect(x - 20, y - 25, 160, 24), f.Name, text);
                DrawBar(new Rect(x, y, 96, 7), f.Health / f.MaxHealth, new Color(.25f, .86f, .65f));
                if (f.Shield > 0) DrawBar(new Rect(x, y + 9, 96, 5), f.Shield / Math.Max(1, teamHeroSettings.tankShield), new Color(.25f, .72f, 1f));
            }
        }
        void DrawSpawnProtection()
        {
            foreach (var slot in roster)
            {
                Fighter f = slot.Fighter;
                if (f == player || !f.IsAlive || !f.HasEffect(EffectKind.SpawnProtection) || !world.HasLineOfSight(player.Position, f.Position)) continue;
                var projected = battleCamera.WorldToScreenPoint(new Vector3(f.Position.X * Scale, 3.0f, f.Position.Y * Scale));
                if (projected.z <= 0 || projected.x < 0 || projected.x > Screen.width || projected.y < 0 || projected.y > Screen.height) continue;
                GUI.Label(new Rect(projected.x - 45, Screen.height - projected.y - 20, 150, 24), "ЗАЩИТА", text);
            }
        }
        void ClearTeamBattle()
        {
            if (pointMarker) Destroy(pointMarker);
            if (payloadVisual) Destroy(payloadVisual);
            pointMarker = null; payloadVisual = null; point = null; payload = null; assists = null; roster.Clear(); killFeed.Clear();
        }
    }
}
