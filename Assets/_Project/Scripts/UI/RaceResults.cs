using RaceReaper.Core;
using RaceReaper.Races;
using UnityEngine;

namespace RaceReaper.UI
{
    /// <summary>
    /// Post-race screen in the 2000s style: huge placing, time, cash and rep earned, slides in from the left
    /// and fades after a few seconds (any key closes it).
    /// </summary>
    public class RaceResults : MonoBehaviour
    {
        public float showFor = 6f;

        string _place, _line1, _line2;
        bool _win;
        float _shownAt = -99f;

        void OnEnable()
        {
            GameEvents.RaceFinished += OnFinished;
        }

        void OnDisable()
        {
            GameEvents.RaceFinished -= OnFinished;
        }


        void OnFinished(string raceId, int position)
        {
            var race = FindRace(raceId);
            _win = position == 1;
            _place = position switch { 1 => "1ST", 2 => "2ND", 3 => "3RD", _ => position + "TH" };
            float t = race ? race.RaceTime : 0f;
            _line1 = $"TIME  {Mathf.FloorToInt(t / 60f)}:{t % 60f:00.00}";
            int cash = race && position - 1 < race.moneyByPosition.Length ? race.moneyByPosition[position - 1] : 0;
            if (race && race.type == RaceType.Drift) cash += Mathf.RoundToInt(race.DriftScore);
            int rep = race && _win ? race.reputationForWin : 0;
            _line2 = $"+ ${Mathf.Max(0, cash):N0}      + {Mathf.Max(0, rep):N0} REP";
            var boss = CareerManager.Instance ? CareerManager.Instance.BossForRace(raceId) : null;
            if (boss != null) _line2 += _win ? $"      {boss.displayName.ToUpperInvariant()} IS DOWN" : $"      {boss.displayName.ToUpperInvariant()} WALKS AWAY";
            _shownAt = Time.unscaledTime;
        }

        static RaceManager FindRace(string id)
        {
            foreach (var r in FindObjectsByType<RaceManager>(FindObjectsSortMode.None)) if (r.raceId == id) return r;
            return null;
        }

        void Update()
        {
            if (Time.unscaledTime - _shownAt < showFor && Time.unscaledTime - _shownAt > 1.5f && UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.anyKey.wasPressedThisFrame)
                _shownAt = -99f;
        }

        void OnGUI()
        {
            float age = Time.unscaledTime - _shownAt;
            if (age > showFor || age < 0f) return;
            UiState.EnsureStyles();
            float w = Screen.width, h = Screen.height, k = h / 1080f;
            float slide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / 0.35f));
            float fade = Mathf.Clamp01((showFor - age) / 0.6f);
            float x = Mathf.Lerp(-700f * k, 0f, slide);
            var panel = new Rect(x, h * 0.3f, 760 * k, 300 * k);
            UiState.Fill(panel, new Color(0f, 0f, 0f, 0.78f * fade));
            UiState.Fill(new Rect(panel.xMax - 10 * k, panel.y, 10 * k, panel.height), (_win ? UiState.Accent : new Color(0.6f, 0.6f, 0.65f)) * new Color(1, 1, 1, fade));
            var c = GUI.color; GUI.color = new Color(1, 1, 1, fade);
            UiState.Big.fontSize = Mathf.RoundToInt(150 * k);
            UiState.Shadowed(new Rect(panel.x + 60 * k, panel.y + 10 * k, 600 * k, 170 * k), _place, UiState.Big, _win ? Color.white : new Color(0.8f, 0.8f, 0.85f));
            UiState.Small.fontSize = Mathf.RoundToInt(30 * k);
            UiState.Shadowed(new Rect(panel.x + 66 * k, panel.y + 185 * k, 680 * k, 40 * k), _line1, UiState.Small, UiState.Ink);
            UiState.Shadowed(new Rect(panel.x + 66 * k, panel.y + 228 * k, 680 * k, 40 * k), _line2, UiState.Small, UiState.Accent);
            GUI.color = c;
        }
    }
}
