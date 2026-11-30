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
    /// <summary>In-game HUD (driving, pursuit, combat, races).</summary>
    public class DebugHud : MonoBehaviour
    {
        public VehicleSwitcher switcher;
        public ComboMeter combo;
        public RaceManager activeRace;
        public TimeOfDay timeOfDay;
        public RadioSystem radio;

        /// <summary>
        /// 2000s street-racing HUD drawn with IMGUI: segmented tachometer arc with a big italic speed readout,
        /// nitro cells, a five-cell heat meter that flashes red/blue in pursuit, money/rep strip and race banner.
        /// </summary>
        void OnGUI()
        {
            UiState.EnsureStyles();
            float w = Screen.width, h = Screen.height;
            float k = h / 1080f;                       // scale with resolution (1080p reference, sharp at 4K)
            var p = PlayerProfile.Data;

            // Top-left: money and reputation.
            var money = new Rect(24 * k, 20 * k, 520 * k, 40 * k);
            UiState.Fill(new Rect(money.x - 8 * k, money.y, 6 * k, 64 * k), UiState.Accent);
            UiState.Big.fontSize = Mathf.RoundToInt(34 * k);
            UiState.Shadowed(money, $"$ {p.money:N0}", UiState.Big, Color.white);
            UiState.Small.fontSize = Mathf.RoundToInt(18 * k);
            string sub = $"REP {p.reputation:N0}    PERKS {p.perkPoints}";
            if (timeOfDay) sub += $"    {(int)timeOfDay.hour:00}:{(int)(timeOfDay.hour % 1f * 60):00}";
            UiState.Shadowed(new Rect(money.x, money.y + 40 * k, 600 * k, 26 * k), sub, UiState.Small, UiState.Ink);
            if (radio && !string.IsNullOrEmpty(radio.NowPlaying))
                UiState.Shadowed(new Rect(money.x, h - 44 * k, 700 * k, 26 * k), "\u266A  " + radio.NowPlaying, UiState.Small, UiState.Ink);

            if (switcher && switcher.InCar && switcher.currentCar) Speedometer(switcher.currentCar, w, h, k);
            Heat(w, k);

            if (combo && combo.Hits > 0)
            {
                UiState.Big.fontSize = Mathf.RoundToInt(56 * k);
                UiState.Shadowed(new Rect(w / 2 - 300 * k, h * 0.26f, 600 * k, 70 * k), $"{combo.Hits} HITS", UiState.Big, Color.white);
                UiState.Small.fontSize = Mathf.RoundToInt(22 * k);
                UiState.Shadowed(new Rect(w / 2 - 300 * k, h * 0.26f + 66 * k, 600 * k, 30 * k),
                    $"x{combo.Multiplier:0.0}{(combo.FinisherReady ? "    FINISHER READY  [F]" : "")}", UiState.Small, UiState.Accent);
            }

            if (activeRace && activeRace.Running)
            {
                UiState.Big.fontSize = Mathf.RoundToInt(activeRace.CountdownLeft > 0 ? 120 * k : 48 * k);
                string line = activeRace.CountdownLeft > 0
                    ? $"{Mathf.CeilToInt(activeRace.CountdownLeft)}"
                    : $"{activeRace.PlayerPosition}/4    {Mathf.FloorToInt(activeRace.RaceTime / 60f)}:{activeRace.RaceTime % 60f:00.00}"
                      + (activeRace.type == RaceType.Drift ? $"    {activeRace.DriftScore:N0} PTS" : "");
                var c = UiState.Big.alignment; UiState.Big.alignment = TextAnchor.MiddleCenter;
                UiState.Shadowed(new Rect(0, 90 * k, w, 140 * k), line, UiState.Big, Color.white);
                UiState.Big.alignment = c;
            }
        }

        void Speedometer(Vehicle.CarController car, float w, float h, float k)
        {
            float r = 150 * k;
            var center = new Vector2(w - r - 50 * k, h - r - 40 * k);
            float speed01 = Mathf.Clamp01(car.SpeedKmh / Mathf.Max(1f, car.maxSpeedKmh));
            const int segs = 36;
            int lit = Mathf.RoundToInt(speed01 * segs);
            // 240-degree arc of tick segments, white -> accent -> red near the top end.
            for (int i = 0; i < segs; i++)
            {
                float t = i / (float)(segs - 1);
                float ang = Mathf.Lerp(-210f, 30f, t);
                Color c = i < lit
                    ? (t < 0.6f ? Color.white : t < 0.85f ? UiState.Accent : new Color(1f, 0.2f, 0.25f))
                    : new Color(1f, 1f, 1f, 0.13f);
                var m = GUI.matrix;
                GUIUtility.RotateAroundPivot(ang + 90f, center);
                UiState.Fill(new Rect(center.x - 3 * k, center.y - r, 6 * k, (i % 6 == 0 ? 26 : 16) * k), c);
                GUI.matrix = m;
            }
            UiState.Big.fontSize = Mathf.RoundToInt(78 * k);
            var a = UiState.Big.alignment; UiState.Big.alignment = TextAnchor.MiddleCenter;
            UiState.Shadowed(new Rect(center.x - r, center.y - 60 * k, 2 * r, 90 * k), $"{car.SpeedKmh:0}", UiState.Big, Color.white);
            UiState.Big.alignment = a;
            UiState.Small.fontSize = Mathf.RoundToInt(18 * k);
            var sa = UiState.Small.alignment; UiState.Small.alignment = TextAnchor.MiddleCenter;
            UiState.Shadowed(new Rect(center.x - r, center.y + 24 * k, 2 * r, 24 * k), car.IsDrifting ? "DRIFT" : "KM/H", UiState.Small, car.IsDrifting ? UiState.Accent : UiState.Ink);
            UiState.Small.alignment = sa;

            // Nitro: eight cells to the left of the gauge.
            const int cells = 8;
            int full = Mathf.CeilToInt(car.Nitro01 * cells - 0.01f);
            for (int i = 0; i < cells; i++)
            {
                var cell = new Rect(center.x - r - 46 * k, center.y + 70 * k - i * 20 * k, 22 * k, 15 * k);
                UiState.Fill(cell, i < full ? new Color(0.3f, 0.85f, 1f) : new Color(1f, 1f, 1f, 0.12f));
            }
            UiState.Small.fontSize = Mathf.RoundToInt(15 * k);
            UiState.Shadowed(new Rect(center.x - r - 52 * k, center.y + 92 * k, 60 * k, 20 * k), "NOS", UiState.Small, new Color(0.3f, 0.85f, 1f));
        }

        void Heat(float w, float k)
        {
            var heat = HeatSystem.Instance;
            if (!heat || !heat.InPursuit) return;
            float cw = 52 * k, ch = 12 * k, gap = 6 * k;
            float total = 5 * cw + 4 * gap, x0 = w / 2 - total / 2, y = 22 * k;
            bool flash = heat.Spotted && Mathf.Repeat(Time.unscaledTime * 3f, 1f) < 0.5f;
            Color on = heat.Spotted ? (flash ? new Color(1f, 0.15f, 0.2f) : new Color(0.25f, 0.45f, 1f)) : new Color(1f, 0.65f, 0.2f);
            for (int i = 0; i < 5; i++)
                UiState.Fill(new Rect(x0 + i * (cw + gap), y, cw, ch), i < heat.Tier ? on : new Color(1f, 1f, 1f, 0.14f));
            UiState.Small.fontSize = Mathf.RoundToInt(20 * k);
            var a = UiState.Small.alignment; UiState.Small.alignment = TextAnchor.MiddleCenter;
            string state = heat.Spotted ? "PURSUIT" : $"COOLDOWN  {heat.Cooldown01 * 100f:0}%";
            UiState.Shadowed(new Rect(0, y + 16 * k, w, 26 * k), $"HEAT {heat.Tier}  ·  {heat.CurrentTier.name.ToUpperInvariant()}  ·  {state}", UiState.Small, Color.white);
            if (!heat.Spotted)
                UiState.Fill(new Rect(x0, y + 46 * k, total * heat.Cooldown01, 4 * k), new Color(1f, 0.65f, 0.2f));
            UiState.Small.alignment = a;
        }
    }
}
