using UnityEngine;

namespace RaceReaper.World
{
    /// <summary>
    /// Day cycle tuned for long sunsets and dawns. Time runs slower around golden hour so the
    /// player actually gets to enjoy it. Drives sun/moon light, ambient color, fog and skybox exposure.
    /// Hours: 0..24. The game mostly lives between 17:00 and 07:00.
    /// </summary>
    [ExecuteAlways]
    public class TimeOfDay : MonoBehaviour
    {
        [Range(0f, 24f)] public float hour = 18.5f;
        public bool running = true;
        [Tooltip("Real minutes for a full 24h cycle at normal speed.")]
        public float minutesPerDay = 48f;
        [Tooltip("Speed multiplier during golden hours (sunset 17-20, dawn 5-7.5). Lower = longer sunsets.")]
        public float goldenHourSpeed = 0.35f;
        [Tooltip("Skip most of the daytime: speed multiplier between 9 and 16.")]
        public float middayFastForward = 4f;

        public Light sun;
        public Light moon;
        public float sunMaxIntensity = 1.6f;
        public float moonMaxIntensity = 0.25f;
        public float northAngle = 30f;

        public Gradient sunColor = DefaultSunColor();
        public Gradient ambientColor = DefaultAmbient();
        public Gradient fogColor = DefaultFog();
        public AnimationCurve fogDensity = new AnimationCurve(
            new Keyframe(0f, 0.012f), new Keyframe(0.25f, 0.02f), new Keyframe(0.5f, 0.004f),
            new Keyframe(0.75f, 0.01f), new Keyframe(1f, 0.012f));

        public float Normalized => hour / 24f;
        public bool IsNight => hour < 5.5f || hour > 20f;

        void Update()
        {
            if (Application.isPlaying && running)
            {
                float speed = 1f;
                if ((hour > 17f && hour < 20f) || (hour > 5f && hour < 7.5f)) speed = goldenHourSpeed;
                else if (hour > 9f && hour < 16f) speed = middayFastForward;
                hour += Time.deltaTime * speed * 24f / (minutesPerDay * 60f);
                if (hour >= 24f) hour -= 24f;
            }
            Apply();
        }

        public void Apply()
        {
            float t = Normalized;
            float sunAngle = (t - 0.25f) * 360f; // 6:00 = horizon, 12:00 = top
            if (sun)
            {
                sun.transform.rotation = Quaternion.Euler(sunAngle, northAngle, 0f);
                float above = Mathf.Clamp01(Mathf.Sin(sunAngle * Mathf.Deg2Rad) * 4f);
                float cap = Core.GameRules.AllowBrightSun ? sunMaxIntensity : Mathf.Min(sunMaxIntensity, Core.GameRules.MaxSunIntensity);
                sun.intensity = cap * above;
                sun.color = sunColor.Evaluate(t);
                sun.enabled = above > 0.001f;
            }
            if (moon)
            {
                moon.transform.rotation = Quaternion.Euler(sunAngle + 180f, northAngle, 0f);
                float above = Mathf.Clamp01(Mathf.Sin((sunAngle + 180f) * Mathf.Deg2Rad) * 4f);
                moon.intensity = moonMaxIntensity * above;
                moon.enabled = above > 0.001f;
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = ambientColor.Evaluate(t);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor.Evaluate(t);
            float density = fogDensity.Evaluate(t);
            // Rule R2: daytime (07:30-17:00) is always foggy/overcast, never a clear bright day.
            if (!Core.GameRules.AllowBrightSun && hour > 7.5f && hour < 17f)
                density = Mathf.Max(density, Core.GameRules.MinDaytimeFogDensity);
            RenderSettings.fogDensity = density;
            if (sun) RenderSettings.sun = sun;
        }

        static Gradient Make(params (float t, string hex)[] keys)
        {
            var g = new Gradient();
            var ck = new GradientColorKey[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                ColorUtility.TryParseHtmlString(keys[i].hex, out var c);
                ck[i] = new GradientColorKey(c, keys[i].t);
            }
            g.SetKeys(ck, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            return g;
        }

        // Times: 0.21 = 05:00, 0.27 = 06:30, 0.5 = noon, 0.74 = 17:45, 0.8 = 19:12, 0.85 = 20:24
        // Rule R2 palette: grey overcast day, purple/magenta sunsets, deep blue nights.
        static Gradient DefaultSunColor() => Make((0.21f, "#C0508A"), (0.27f, "#D89AA8"), (0.5f, "#C8CCD2"), (0.72f, "#E08A9A"), (0.78f, "#B04AA0"), (0.84f, "#6A2A80"));
        static Gradient DefaultAmbient() => Make((0f, "#0A0E22"), (0.22f, "#2E2246"), (0.5f, "#6E7884"), (0.74f, "#5A3A64"), (0.82f, "#241A3E"), (1f, "#0A0E22"));
        static Gradient DefaultFog() => Make((0f, "#0C1228"), (0.22f, "#4E3A62"), (0.5f, "#8C949C"), (0.74f, "#8A4E86"), (0.82f, "#3A2850"), (1f, "#0C1228"));
    }
}
