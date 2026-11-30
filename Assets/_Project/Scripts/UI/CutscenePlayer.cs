using System;
using System.Collections;
using RaceReaper.Core;
using UnityEngine;

namespace RaceReaper.UI
{
    [Serializable]
    public class CutsceneShot
    {
        public Vector3 cameraPosition;
        public Vector3 lookAt;
        public float duration = 3f;
        [TextArea] public string caption;
        public TransitionStyle transitionIn = TransitionStyle.FlashCut;
    }

    /// <summary>
    /// Mid-2000s in-engine cutscenes (R11): letterbox, grain, flash/glitch cuts between camera shots,
    /// slow camera drift and typewriter captions. Gameplay input is blocked while playing. Any key skips.
    /// </summary>
    public class CutscenePlayer : MonoBehaviour
    {
        public static CutscenePlayer Instance { get; private set; }
        public float drift = 2.5f;

        public bool Playing { get; private set; }

        // Optional full-screen title card shown over the first shot (boss list card).
        string _cardRank, _cardName, _cardEpithet, _cardBio, _cardRide;
        float _cardStart = -99f;
        public void SetTitleCard(string rank, string name, string epithet, string bio, string ride)
        {
            _cardRank = rank; _cardName = name; _cardEpithet = epithet; _cardBio = bio; _cardRide = ride;
            _cardStart = -99f;
        }
        string _caption = "";
        float _chars;
        bool _skip;

        void Awake() => Instance = this;

        public void Play(string id, CutsceneShot[] shots, bool onlyOnce = true, Action onDone = null)
        {
            if (Playing) return;
            if (onlyOnce && PlayerProfile.Data.seenCutscenes.Contains(id)) { onDone?.Invoke(); return; }
            StartCoroutine(Run(id, shots, onDone));
        }

        IEnumerator Run(string id, CutsceneShot[] shots, Action onDone)
        {
            Playing = true; _skip = false;
            InputReader.Blocked = true;
            var cam = new GameObject("Cutscene Camera").AddComponent<Camera>();
            cam.depth = 50;
            cam.farClipPlane = 2000f;
            var st = ScreenTransition.Instance;
            if (st) st.CutsceneMode = true;

            if (_cardName != null) _cardStart = Time.unscaledTime;
            foreach (var shot in shots)
            {
                if (_skip) break;
                if (st) st.Play(shot.transitionIn);
                Vector3 start = shot.cameraPosition;
                Vector3 drifted = start + (shot.lookAt - start).normalized * drift + Vector3.up * 0.5f;
                _caption = shot.caption ?? ""; _chars = 0f;
                for (float t = 0; t < shot.duration && !_skip; t += Time.unscaledDeltaTime)
                {
                    float k = t / shot.duration;
                    cam.transform.position = Vector3.Lerp(start, drifted, Mathf.SmoothStep(0f, 1f, k));
                    cam.transform.rotation = Quaternion.LookRotation(shot.lookAt - cam.transform.position);
                    _chars += 40f * Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            if (st) { st.Play(TransitionStyle.GlitchFade); st.CutsceneMode = false; }
            Destroy(cam.gameObject);
            InputReader.Blocked = false;
            _caption = "";
            _cardName = null;
            Playing = false;
            if (!PlayerProfile.Data.seenCutscenes.Contains(id)) PlayerProfile.Data.seenCutscenes.Add(id);
            PlayerProfile.Save();
            onDone?.Invoke();
        }

        void Update()
        {
            if (!Playing) return;
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k != null && k.anyKey.wasPressedThisFrame && Time.timeSinceLevelLoad > 1f) _skip = true;
        }

        void OnGUI()
        {
            if (!Playing) return;
            UiState.EnsureStyles();
            DrawCard();
            if (string.IsNullOrEmpty(_caption)) return;
            string shown = _caption.Substring(0, Mathf.Min(_caption.Length, (int)_chars));
            var style = new GUIStyle(UiState.Title) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            GUI.Label(new Rect(Screen.width * 0.1f, Screen.height * 0.8f, Screen.width * 0.8f, 60), shown, style);
        }

        // Boss list card: rank, huge name, epithet, dossier line, ride strip. Slides in, holds ~3.4 s.
        void DrawCard()
        {
            if (_cardName == null || _cardStart < 0f) return;
            float age = Time.unscaledTime - _cardStart;
            if (age > 3.6f) return;
            float w = Screen.width, h = Screen.height, k = h / 1080f;
            float inT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / 0.3f)), outT = Mathf.Clamp01((3.6f - age) / 0.4f);
            float a = inT * outT;
            float x = Mathf.Lerp(-400f * k, 0f, inT) + w * 0.06f;
            UiState.Fill(new Rect(0, h * 0.22f, w, h * 0.5f), new Color(0f, 0f, 0f, 0.55f * a));
            UiState.Fill(new Rect(x - 20 * k, h * 0.26f, 10 * k, h * 0.42f), new Color(1f, 0.12f, 0.18f, a));
            var c = GUI.color; GUI.color = new Color(1, 1, 1, a);
            UiState.Small.fontSize = Mathf.RoundToInt(30 * k);
            UiState.Shadowed(new Rect(x, h * 0.26f, w, 40 * k), _cardRank, UiState.Small, new Color(1f, 0.25f, 0.3f));
            UiState.Big.fontSize = Mathf.RoundToInt(170 * k);
            UiState.Shadowed(new Rect(x - 6 * k, h * 0.29f, w, 200 * k), _cardName.ToUpperInvariant(), UiState.Big, Color.white);
            UiState.Small.fontSize = Mathf.RoundToInt(34 * k);
            UiState.Shadowed(new Rect(x, h * 0.29f + 190 * k, w, 44 * k), _cardEpithet, UiState.Small, UiState.Accent);
            UiState.Small.fontSize = Mathf.RoundToInt(24 * k);
            UiState.Shadowed(new Rect(x, h * 0.29f + 240 * k, w * 0.8f, 34 * k), _cardBio, UiState.Small, UiState.Ink);
            UiState.Shadowed(new Rect(x, h * 0.29f + 280 * k, w * 0.8f, 34 * k), "RIDE  ·  " + (_cardRide ?? "").ToUpperInvariant(), UiState.Small, new Color(0.7f, 0.7f, 0.75f));
            GUI.color = c;
        }
    }
}
