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
            if (!Playing || string.IsNullOrEmpty(_caption)) return;
            UiState.EnsureStyles();
            string shown = _caption.Substring(0, Mathf.Min(_caption.Length, (int)_chars));
            var style = new GUIStyle(UiState.Title) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            GUI.Label(new Rect(Screen.width * 0.1f, Screen.height * 0.8f, Screen.width * 0.8f, 60), shown, style);
        }
    }
}
