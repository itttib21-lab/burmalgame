using UnityEngine;

namespace Canyon
{
    public sealed partial class ArenaMatch
    {
        const string PrefSensitivity = "Mellstroynost.MouseSensitivity";
        const string PrefInvertX = "Mellstroynost.InvertX";
        const string PrefInvertY = "Mellstroynost.InvertY";
        const string PrefSound = "Mellstroynost.Sound";
        readonly MatchPauseState pauseState = new MatchPauseState();
        float lookSensitivity = 1f, priorTimeScale = 1f;
        bool invertX, invertY, waitForMouseRelease, skipNextLook;

        void LoadPreferences()
        {
            lookSensitivity = MatchSettings.ClampSensitivity(PlayerPrefs.GetFloat(PrefSensitivity, 1f));
            invertX = PlayerPrefs.GetInt(PrefInvertX, 0) != 0;
            invertY = PlayerPrefs.GetInt(PrefInvertY, 0) != 0;
            audioFeedback.SoundEnabled = PlayerPrefs.GetInt(PrefSound, 1) != 0;
        }
        void SavePreferences()
        {
            PlayerPrefs.SetFloat(PrefSensitivity, lookSensitivity);
            PlayerPrefs.SetInt(PrefInvertX, invertX ? 1 : 0);
            PlayerPrefs.SetInt(PrefInvertY, invertY ? 1 : 0);
            PlayerPrefs.SetInt(PrefSound, audioFeedback.SoundEnabled ? 1 : 0);
            PlayerPrefs.Save();
        }
        void PauseMatch()
        {
            if (!pauseState.Pause(inMatch, ended)) return;
            priorTimeScale = Time.timeScale;
            Time.timeScale = 0;
            secondary = ability = ultimate = taunt = false;
            accumulator = 0;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }
        void ResumeMatch()
        {
            if (!pauseState.Resume()) return;
            Time.timeScale = priorTimeScale;
            // Do not let the menu click fire and ignore accumulated mouse motion on resume.
            waitForMouseRelease = true; skipNextLook = true;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }
        void ReleasePause()
        {
            if (pauseState.Paused) Time.timeScale = priorTimeScale;
            pauseState.Reset(); waitForMouseRelease = false; skipNextLook = false;
        }
        void OnApplicationFocus(bool focused)
        {
            if (initialized && active == this && !focused) PauseMatch();
        }
        void DrawPauseMenu()
        {
            Color oldColor = GUI.color;
            GUI.color = new Color(0, 0, 0, .72f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = oldColor;
            Matrix4x4 oldMatrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1000f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1000 * scale) / 2, (Screen.height - 720 * scale) / 2, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            LobbyStyles();
            Panel(new Rect(210, 65, 580, 590), new Color(.03f, .07f, .12f, .96f));
            GUI.Label(new Rect(365, 88, 300, 50), pauseState.ConfirmExit ? "ВЫЙТИ?" : "ПАУЗА", lobbyBig);
            if (pauseState.ConfirmExit)
            {
                GUI.Label(new Rect(260, 210, 520, 55), "Текущий матч будет потерян.", lobbySmall);
                if (LobbyButton(new Rect(265, 300, 220, 55), "ОСТАТЬСЯ", Color.white)) pauseState.CancelExit();
                if (LobbyButton(new Rect(510, 300, 220, 55), "ВЫЙТИ", new Color(1f, .48f, .32f))) CleanMatch();
            }
            else
            {
                GUI.Label(new Rect(260, 170, 460, 35), "Чувствительность: " + lookSensitivity.ToString("0.00") + "x", lobbySmall);
                if (LobbyButton(new Rect(260, 210, 90, 42), "−", Color.white)) { lookSensitivity = MatchSettings.ClampSensitivity(lookSensitivity - .1f); SavePreferences(); }
                if (LobbyButton(new Rect(365, 210, 90, 42), "+", Color.white)) { lookSensitivity = MatchSettings.ClampSensitivity(lookSensitivity + .1f); SavePreferences(); }
                if (LobbyButton(new Rect(260, 275, 470, 46), invertX ? "ИНВЕРСИЯ X: ВКЛ" : "ИНВЕРСИЯ X: ВЫКЛ", Color.white)) { invertX = !invertX; SavePreferences(); }
                if (LobbyButton(new Rect(260, 330, 470, 46), invertY ? "ИНВЕРСИЯ Y: ВКЛ" : "ИНВЕРСИЯ Y: ВЫКЛ", Color.white)) { invertY = !invertY; SavePreferences(); }
                if (LobbyButton(new Rect(260, 385, 470, 46), audioFeedback.SoundEnabled ? "ЗВУК: ВКЛ" : "ЗВУК: ВЫКЛ", Color.white)) { audioFeedback.SoundEnabled = !audioFeedback.SoundEnabled; SavePreferences(); }
                if (LobbyButton(new Rect(260, 452, 470, 52), "ПРОДОЛЖИТЬ", new Color(.22f, .82f, .96f))) ResumeMatch();
                if (LobbyButton(new Rect(260, 515, 470, 52), "ВЫЙТИ В ЛОББИ", Color.white)) pauseState.RequestExit();
            }
            GUI.matrix = oldMatrix;
        }
    }
}
