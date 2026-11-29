using System;
using System.Collections;
using UnityEngine;

namespace RaceReaper.UI
{
    public enum TransitionStyle { FlashCut, GlitchFade, Letterbox, StaticNoise }

    /// <summary>
    /// Mid-2000s style transitions (R11): white flash cuts, RGB-split glitch fades, letterbox bars,
    /// TV static. Drawn with OnGUI from generated textures so it needs no assets.
    /// Usage: ScreenTransition.Instance.Play(TransitionStyle.GlitchFade, () => LoadNext());
    /// </summary>
    public class ScreenTransition : MonoBehaviour
    {
        public static ScreenTransition Instance { get; private set; }

        public float duration = 0.9f;
        public Color tint = new Color(0.55f, 0.2f, 0.8f);   // purple accent, matches the grading
        [Range(0f, 1f)] public float permanentGrain = 0.06f;
        public bool permanentLetterboxInCutscenes = true;

        public bool CutsceneMode { get; set; }
        public bool Playing { get; private set; }

        Texture2D _white, _noise;
        float _alpha, _glitch, _bars, _static;

        void Awake()
        {
            if (Instance && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _white = Texture2D.whiteTexture;
            _noise = new Texture2D(256, 256, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            RegenerateNoise();
        }

        void RegenerateNoise()
        {
            var px = new Color32[256 * 256];
            for (int i = 0; i < px.Length; i++) { byte v = (byte)UnityEngine.Random.Range(0, 256); px[i] = new Color32(v, v, v, 255); }
            _noise.SetPixels32(px);
            _noise.Apply();
        }

        public void Play(TransitionStyle style, Action atMidpoint = null) => StartCoroutine(Run(style, atMidpoint));

        IEnumerator Run(TransitionStyle style, Action mid)
        {
            Playing = true;
            float half = duration / 2f;
            for (float t = 0; t < half; t += Time.unscaledDeltaTime) { Set(style, t / half); yield return null; }
            Set(style, 1f);
            mid?.Invoke();
            yield return null;
            for (float t = 0; t < half; t += Time.unscaledDeltaTime) { Set(style, 1f - t / half); yield return null; }
            Set(style, 0f);
            Playing = false;
        }

        void Set(TransitionStyle s, float k)
        {
            _alpha = _glitch = _bars = _static = 0f;
            switch (s)
            {
                case TransitionStyle.FlashCut: _alpha = k * k; break;
                case TransitionStyle.GlitchFade: _alpha = k; _glitch = Mathf.Sin(k * Mathf.PI); break;
                case TransitionStyle.Letterbox: _bars = k; _alpha = k > 0.9f ? (k - 0.9f) * 10f : 0f; break;
                case TransitionStyle.StaticNoise: _static = k; _alpha = k * 0.7f; break;
            }
        }

        void Update()
        {
            if (Time.frameCount % 2 == 0 && (_static > 0f || permanentGrain > 0f)) RegenerateNoise();
        }

        void OnGUI()
        {
            GUI.depth = -1000;
            float w = Screen.width, h = Screen.height;
            var old = GUI.color;

            if (permanentGrain > 0f)
            {
                GUI.color = new Color(1, 1, 1, permanentGrain);
                GUI.DrawTextureWithTexCoords(new Rect(0, 0, w, h), _noise, new Rect(UnityEngine.Random.value, UnityEngine.Random.value, w / 256f, h / 256f));
            }

            float bar = Mathf.Max(_bars, CutsceneMode && permanentLetterboxInCutscenes ? 1f : 0f) * h * 0.12f;
            if (bar > 0f)
            {
                GUI.color = Color.black;
                GUI.DrawTexture(new Rect(0, 0, w, bar), _white);
                GUI.DrawTexture(new Rect(0, h - bar, w, bar), _white);
            }

            if (_glitch > 0f)
            {
                for (int i = 0; i < 8; i++)
                {
                    float y = UnityEngine.Random.value * h, sh = UnityEngine.Random.Range(4f, 40f);
                    float off = (UnityEngine.Random.value - 0.5f) * 80f * _glitch;
                    GUI.color = new Color(1f, 0f, 0.3f, 0.35f * _glitch); GUI.DrawTexture(new Rect(off, y, w, sh), _white);
                    GUI.color = new Color(0f, 0.9f, 1f, 0.35f * _glitch); GUI.DrawTexture(new Rect(-off, y + 3, w, sh), _white);
                }
            }

            if (_static > 0f)
            {
                GUI.color = new Color(1, 1, 1, _static);
                GUI.DrawTextureWithTexCoords(new Rect(0, 0, w, h), _noise, new Rect(UnityEngine.Random.value, UnityEngine.Random.value, w / 128f, h / 128f));
            }

            if (_alpha > 0f)
            {
                GUI.color = new Color(tint.r * 0.15f, tint.g * 0.15f, tint.b * 0.15f, _alpha);
                GUI.DrawTexture(new Rect(0, 0, w, h), _white);
            }
            GUI.color = old;
        }
    }
}
