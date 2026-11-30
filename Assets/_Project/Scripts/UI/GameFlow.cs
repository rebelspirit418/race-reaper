using RaceReaper.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RaceReaper.UI
{
    /// <summary>
    /// Title screen (continue / new game / quit), pause menu on Esc (resume, perks, settings, quit),
    /// settings for quality, music and effects volume, saved in the profile.
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        enum Screen2 { Title, Playing, Paused, Perks, Settings }
        Screen2 _screen = Screen2.Title;
        Screen2 _settingsReturn = Screen2.Title;
        public Audio.RadioSystem radio;
        public System.Action onNewGameStarted;

        void Start()
        {
            ApplySettings();
            UiState.TryOpen(this);
            Time.timeScale = 0f;
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k == null || _screen == Screen2.Title) return;
            if (!k.escapeKey.wasPressedThisFrame) return;
            if (_screen == Screen2.Playing && !UiState.AnyOpen) { _screen = Screen2.Paused; UiState.TryOpen(this); Time.timeScale = 0f; }
            else if (_screen != Screen2.Playing && UiState.IsOpen(this)) Resume();
        }

        void Resume()
        {
            _screen = Screen2.Playing;
            UiState.Close(this);
            Time.timeScale = 1f;
        }

        void ApplySettings()
        {
            var p = PlayerProfile.Data;
            if (p.qualityLevel >= 0 && p.qualityLevel < QualitySettings.names.Length) QualitySettings.SetQualityLevel(p.qualityLevel, true);
            if (radio) radio.volume = p.musicVolume;
            AudioListener.volume = p.sfxVolume;
        }

        void OnGUI()
        {
            if (_screen == Screen2.Playing) return;
            UiState.EnsureStyles();
            float w = UnityEngine.Screen.width, h = UnityEngine.Screen.height;
            float k = h / 1080f;
            GUI.color = new Color(0f, 0f, 0f, _screen == Screen2.Title ? 0.55f : 0.72f);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;
            // Left-hand menu column like 2000s racers: logo on top, list below, accent bar down the edge.
            float x = w * 0.07f;
            UiState.Fill(new Rect(x - 18 * k, h * 0.16f, 8 * k, h * 0.7f), UiState.Accent);
            if (_screen == Screen2.Title)
            {
                UiState.Big.fontSize = Mathf.RoundToInt(110 * k);
                UiState.Shadowed(new Rect(x, h * 0.14f, w * 0.8f, 130 * k), "RACE REAPER", UiState.Big, Color.white);
                UiState.Small.fontSize = Mathf.RoundToInt(22 * k);
                UiState.Shadowed(new Rect(x + 6 * k, h * 0.14f + 128 * k, w * 0.8f, 30 * k), "THE CITY NEVER SLEEPS.  NEITHER DO YOU.", UiState.Small, UiState.Accent);
            }
            UiState.Title.fontSize = Mathf.RoundToInt(34 * k);
            UiState.Button.fontSize = Mathf.RoundToInt(22 * k);
            GUILayout.BeginArea(new Rect(x, h * (_screen == Screen2.Title ? 0.42f : 0.2f), 520 * k, h * 0.6f));
            switch (_screen)
            {
                case Screen2.Title: DrawTitle(); break;
                case Screen2.Paused: DrawPause(); break;
                case Screen2.Perks: DrawPerks(); break;
                case Screen2.Settings: DrawSettings(); break;
            }
            GUILayout.EndArea();
        }

        void DrawTitle()
        {
            GUILayout.Space(10);
            bool hasSave = PlayerProfile.Data.reputation > 0 || PlayerProfile.Data.completedRaces.Count > 0;
            if (hasSave && GUILayout.Button("Continue", UiState.Button, GUILayout.Height(44))) Resume();
            if (GUILayout.Button(hasSave ? "New game (erases progress)" : "New game", UiState.Button, GUILayout.Height(44)))
            {
                if (hasSave) PlayerProfileReset();
                Resume();
                onNewGameStarted?.Invoke();
            }
            if (GUILayout.Button("Settings", UiState.Button, GUILayout.Height(44))) { _settingsReturn = _screen; _screen = Screen2.Settings; }
            if (GUILayout.Button("Quit", UiState.Button, GUILayout.Height(44))) Application.Quit();
        }

        static void PlayerProfileReset()
        {
            var fresh = new ProfileData();
            var d = PlayerProfile.Data;
            fresh.musicVolume = d.musicVolume; fresh.sfxVolume = d.sfxVolume; fresh.qualityLevel = d.qualityLevel;
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(fresh), d);
            Economy.ShopSystem.EnsureStarterCar();
            PlayerProfile.Save();
        }

        void DrawPause()
        {
            GUILayout.Label("PAUSED", UiState.Title);
            if (GUILayout.Button("Resume", UiState.Button, GUILayout.Height(40))) Resume();
            if (GUILayout.Button($"Perks ({PlayerProfile.Data.perkPoints} points)", UiState.Button, GUILayout.Height(40))) _screen = Screen2.Perks;
            if (GUILayout.Button("Settings", UiState.Button, GUILayout.Height(40))) { _settingsReturn = _screen; _screen = Screen2.Settings; }
            if (GUILayout.Button("Save and quit", UiState.Button, GUILayout.Height(40))) { PlayerProfile.Save(); Application.Quit(); }
        }

        void DrawPerks()
        {
            GUILayout.Label($"PERKS  -  {PlayerProfile.Data.perkPoints} points", UiState.Title);
            var ps = PerkSystem.Instance;
            if (ps)
                foreach (var p in ps.perks)
                {
                    bool owned = ps.Owns(p.perkId);
                    GUI.enabled = !owned && PlayerProfile.Data.perkPoints >= p.cost;
                    if (GUILayout.Button($"{p.displayName} ({p.cost}) - {p.description}{(owned ? "  [owned]" : "")}", UiState.Button)) ps.Buy(p);
                    GUI.enabled = true;
                }
            if (GUILayout.Button("Back", UiState.Button)) _screen = Screen2.Paused;
        }

        void DrawSettings()
        {
            var p = PlayerProfile.Data;
            GUILayout.Label("SETTINGS", UiState.Title);
            GUILayout.Label($"Graphics: {(p.qualityLevel >= 0 ? QualitySettings.names[Mathf.Min(p.qualityLevel, QualitySettings.names.Length - 1)] : QualitySettings.names[QualitySettings.GetQualityLevel()])}", UiState.Text);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < QualitySettings.names.Length; i++)
                if (GUILayout.Button(QualitySettings.names[i], UiState.Button)) { p.qualityLevel = i; ApplySettings(); }
            GUILayout.EndHorizontal();
            GUILayout.Label($"Music {Mathf.RoundToInt(p.musicVolume * 100)}%", UiState.Text);
            p.musicVolume = GUILayout.HorizontalSlider(p.musicVolume, 0f, 1f);
            GUILayout.Label($"Effects {Mathf.RoundToInt(p.sfxVolume * 100)}%", UiState.Text);
            p.sfxVolume = GUILayout.HorizontalSlider(p.sfxVolume, 0f, 1f);
            ApplySettings();
            if (GUILayout.Button("Back", UiState.Button)) { PlayerProfile.Save(); _screen = _settingsReturn; }
        }
    }
}
