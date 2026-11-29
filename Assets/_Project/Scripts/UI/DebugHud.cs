using RaceReaper.Audio;
using RaceReaper.Combat;
using RaceReaper.Core;
using RaceReaper.Heat;
using RaceReaper.Player;
using RaceReaper.Races;
using RaceReaper.World;
using UnityEngine;

namespace RaceReaper.UI
{
    /// <summary>Temporary on-screen HUD for prototyping (no UI assets needed). Replace with real UI later.</summary>
    public class DebugHud : MonoBehaviour
    {
        public VehicleSwitcher switcher;
        public ComboMeter combo;
        public RaceManager activeRace;
        public TimeOfDay timeOfDay;
        public RadioSystem radio;

        GUIStyle _big, _small;

        void OnGUI()
        {
            if (_big == null)
            {
                _big = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold };
                _small = new GUIStyle(GUI.skin.label) { fontSize = 18 };
            }

            float w = Screen.width, h = Screen.height;
            var p = PlayerProfile.Data;
            GUI.Label(new Rect(20, 20, 600, 30), $"$ {p.money:N0}   REP {p.reputation:N0}   PERKS {p.perkPoints}", _small);

            if (timeOfDay) GUI.Label(new Rect(20, 45, 300, 30), $"{(int)timeOfDay.hour:00}:{(int)(timeOfDay.hour % 1f * 60):00}", _small);
            if (radio && !string.IsNullOrEmpty(radio.NowPlaying)) GUI.Label(new Rect(20, 70, 600, 30), $"RADIO: {radio.NowPlaying}", _small);

            if (switcher && switcher.InCar)
            {
                var car = switcher.currentCar;
                GUI.Label(new Rect(w - 260, h - 110, 240, 50), $"{car.SpeedKmh:0} km/h", _big);
                GUI.Label(new Rect(w - 260, h - 60, 240, 30), $"NOS {car.Nitro01 * 100f:0}%{(car.IsDrifting ? "   DRIFT" : "")}", _small);
            }

            var heat = HeatSystem.Instance;
            if (heat && heat.InPursuit)
            {
                string state = heat.Spotted ? "PURSUIT" : $"COOLDOWN {heat.Cooldown01 * 100f:0}%";
                GUI.Label(new Rect(w / 2 - 250, 20, 500, 40), $"HEAT {heat.Tier}: {heat.CurrentTier.name}  -  {state}", _small);
            }

            if (combo && combo.Hits > 0)
                GUI.Label(new Rect(w / 2 - 150, h * 0.3f, 300, 50), $"{combo.Hits} HITS  x{combo.Multiplier:0.0}{(combo.FinisherReady ? "  FINISHER!" : "")}", _big);

            if (activeRace && activeRace.Running)
            {
                string line = activeRace.CountdownLeft > 0
                    ? $"{Mathf.CeilToInt(activeRace.CountdownLeft)}"
                    : $"POS {activeRace.PlayerPosition}   {activeRace.RaceTime:0.00}s" + (activeRace.type == RaceType.Drift ? $"   DRIFT {activeRace.DriftScore:N0}" : "");
                GUI.Label(new Rect(w / 2 - 200, 70, 400, 50), line, _big);
            }
        }
    }
}
