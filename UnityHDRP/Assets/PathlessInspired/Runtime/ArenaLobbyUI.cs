using System.Linq;
using UnityEngine;

namespace Canyon
{
    public sealed partial class ArenaMatch
    {
        int lobbyTab;
        int roleFilter;
        GUIStyle lobbyTitle, lobbySmall, lobbyBig, lobbyButton, lobbyField;
        void LobbyStyles()
        {
            if (lobbyTitle != null) return;
            lobbyTitle = new GUIStyle(GUI.skin.label) { font = font, fontSize = 30, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            lobbySmall = new GUIStyle(GUI.skin.label) { font = font, fontSize = 19, normal = { textColor = Color.white } };
            lobbyBig = new GUIStyle(lobbyTitle) { fontSize = 42, alignment = TextAnchor.MiddleCenter };
            lobbyButton = new GUIStyle(GUI.skin.button) { font = font, fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            lobbyField = new GUIStyle(GUI.skin.textField) { font = font, fontSize = 20 };
        }
        static void Panel(Rect rect, Color color)
        {
            Color old = GUI.color; GUI.color = color; GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = old;
        }
        bool LobbyButton(Rect rect, string label, Color tint)
        {
            Color old = GUI.backgroundColor; GUI.backgroundColor = tint;
            bool pressed = GUI.Button(rect, label, lobbyButton); GUI.backgroundColor = old; return pressed;
        }
        void DrawLobby()
        {
            LobbyStyles();
            Matrix4x4 oldMatrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1600 * scale) / 2, (Screen.height - 900 * scale) / 2, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            Panel(new Rect(0, 0, 1600, 76), new Color(.025f, .05f, .10f, .91f));
            GUI.Label(new Rect(40, 20, 300, 40), "МЕЛЛСТРОЙНОСТЬ", lobbyTitle);
            string[] tabs = { "ИГРАТЬ", "БОЙЦЫ", "АРЕНЫ" };
            for (int i = 0; i < tabs.Length; i++)
                if (LobbyButton(new Rect(385 + i * 165, 16, 150, 45), tabs[i], i == lobbyTab ? new Color(.85f, .96f, 1) : new Color(.42f, .57f, .72f))) lobbyTab = i;
            GUI.Label(new Rect(1170, 18, 120, 35), "НИК", lobbySmall);
            nickname = GUI.TextField(new Rect(1240, 18, 290, 38), nickname, 16, lobbyField);

            Panel(new Rect(48, 480, 330, 307), new Color(.035f, .075f, .14f, .90f));
            GUI.Label(new Rect(70, 500, 285, 40), teamMode ? (payloadMode ? "ГРУЗ 6 НА 6" : "ЗАХВАТ 6 НА 6") : "СВОБОДНЫЙ БОЙ", lobbyTitle);
            GUI.Label(new Rect(70, 550, 285, 30), "Карта: " + maps.All.ElementAt(selectedMap).Name, lobbySmall);
            GUI.Label(new Rect(70, 586, 180, 30), teamMode ? "Ботов: 11" : "Ботов: " + botCount, lobbySmall);
            if (!teamMode && LobbyButton(new Rect(230, 582, 50, 37), "−", Color.white)) botCount = Mathf.Max(1, botCount - 1);
            if (!teamMode && LobbyButton(new Rect(290, 582, 50, 37), "+", Color.white)) botCount = Mathf.Min(5, botCount + 1);
            if (LobbyButton(new Rect(70, 638, 270, 56), "ВЫБРАТЬ КАРТУ", new Color(.78f, .86f, .90f))) lobbyTab = 2;
            if (LobbyButton(new Rect(70, 708, 270, 58), "ИГРАТЬ", new Color(1f, .9f, .15f))) Begin();

            if (LobbyButton(new Rect(70, 792, 270, 46), teamMode ? (payloadMode ? "РЕЖИМ: ГРУЗ" : "РЕЖИМ: ЗАХВАТ") : "РЕЖИМ: БОЙ", Color.white))
            {
                if (teamMode && !payloadMode) payloadMode = true;
                else if (teamMode) { teamMode = false; payloadMode = false; }
                else { teamMode = true; payloadMode = false; }
            }
            if (!string.IsNullOrEmpty(lobbyError)) GUI.Label(new Rect(42, 94, 550, 35), lobbyError, lobbySmall);
            GUI.Label(new Rect(650, 100, 300, 50), characterNames[selectedCharacter], lobbyBig);
            Panel(new Rect(1200, 165, 345, 285), new Color(.035f, .075f, .14f, .84f));
            GUI.Label(new Rect(1225, 185, 300, 40), lobbyTab == 2 ? "ВЫБОР АРЕНЫ" : "БОЕЦ", lobbyTitle);
            if (lobbyTab == 2)
            {
                var map = maps.All.ElementAt(selectedMap);
                GUI.Label(new Rect(1225, 240, 310, 55), map.Name, lobbySmall);
                GUI.Label(new Rect(1225, 300, 310, 75), map.Feature, lobbySmall);
                if (LobbyButton(new Rect(1225, 378, 80, 46), "<", Color.white)) selectedMap = (selectedMap + maps.All.Count() - 1) % maps.All.Count();
                if (LobbyButton(new Rect(1435, 378, 80, 46), ">", Color.white)) selectedMap = (selectedMap + 1) % maps.All.Count();
            }
            else
            {
                GUI.Label(new Rect(1225, 243, 300, 35), characterNames[selectedCharacter], lobbySmall);
                GUI.Label(new Rect(1225, 285, 300, 75), TeamHeroRules.RoleName(TeamHeroRules.Role(characterIds[selectedCharacter])) + (characterIds[selectedCharacter] == "mytya" ? "\nE лечит союзников вблизи" : characterIds[selectedCharacter] == "fog" ? "\nE защищает союзников" : "\nВыбери персонажа"), lobbySmall);
                if (LobbyButton(new Rect(1225, 378, 80, 46), "<", Color.white)) ChangeCharacter((selectedCharacter + characterIds.Length - 1) % characterIds.Length);
                if (LobbyButton(new Rect(1435, 378, 80, 46), ">", Color.white)) ChangeCharacter((selectedCharacter + 1) % characterIds.Length);
            }
            if (LobbyButton(new Rect(1270, 805, 275, 62), audioFeedback.SoundEnabled ? "ЗВУК: ВКЛ" : "ЗВУК: ВЫКЛ", new Color(.72f, .80f, .84f)))
            { audioFeedback.SoundEnabled = !audioFeedback.SoundEnabled; SavePreferences(); }
            string[] filters = { "ВСЕ", "ТАНК", "УРОН", "ПОДДЕРЖКА" };
            for (int i = 0; i < filters.Length; i++)
                if (LobbyButton(new Rect(400 + i * 170, 735, 160, 46), filters[i], roleFilter == i ? new Color(.22f, .82f, .96f) : Color.white)) roleFilter = i;
            for (int i = 0; i < characterNames.Length; i++)
            {
                var role = TeamHeroRules.Role(characterIds[i]);
                if (roleFilter != 0 && (int)role + 1 != roleFilter) continue;
                Color tint = i == selectedCharacter ? new Color(.22f, .82f, .96f) : new Color(.72f, .80f, .84f);
                if (LobbyButton(new Rect(400 + i * 157, 805, 148, 62), characterNames[i], tint)) ChangeCharacter(i);
            }
            GUI.matrix = oldMatrix;
        }
        void ChangeCharacter(int next)
        {
            if (next == selectedCharacter) return;
            selectedCharacter = next; RefreshPreview();
        }
    }
}
