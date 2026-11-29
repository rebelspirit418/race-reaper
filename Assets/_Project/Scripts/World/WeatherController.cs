using UnityEngine;

namespace RaceReaper.World
{
    /// <summary>
    /// Rain and road wetness. Publishes global shader values so road materials can show puddles and reflections:
    /// _GlobalWetness (0..1) and _GlobalRain (0..1). Optional rain particle system follows the camera.
    /// </summary>
    public class WeatherController : MonoBehaviour
    {
        [Range(0f, 1f)] public float rain;
        [Range(0f, 1f)] public float targetRain;
        public float rainChangeSpeed = 0.05f;
        public float wetUpSpeed = 0.08f;
        public float dryDownSpeed = 0.01f;
        public ParticleSystem rainParticles;
        public float maxRainEmission = 4000f;
        public bool randomWeather = true;
        public Vector2 weatherChangeInterval = new Vector2(120f, 360f);

        public float Wetness { get; private set; }

        static readonly int WetId = Shader.PropertyToID("_GlobalWetness");
        static readonly int RainId = Shader.PropertyToID("_GlobalRain");
        float _nextChange;

        void Start() => _nextChange = Time.time + Random.Range(weatherChangeInterval.x, weatherChangeInterval.y);

        void Update()
        {
            if (randomWeather && Time.time > _nextChange)
            {
                targetRain = Random.value < 0.45f ? Random.Range(0.3f, 1f) : 0f;
                _nextChange = Time.time + Random.Range(weatherChangeInterval.x, weatherChangeInterval.y);
            }

            rain = Mathf.MoveTowards(rain, targetRain, rainChangeSpeed * Time.deltaTime);
            Wetness = rain > 0.05f
                ? Mathf.MoveTowards(Wetness, 1f, wetUpSpeed * rain * Time.deltaTime)
                : Mathf.MoveTowards(Wetness, 0f, dryDownSpeed * Time.deltaTime);

            Shader.SetGlobalFloat(WetId, Mathf.Max(Wetness, Core.GameRules.MinStreetWetness)); // streets always a bit wet at night: 2000s look
            Shader.SetGlobalFloat(RainId, rain);

            if (rainParticles)
            {
                var em = rainParticles.emission;
                em.rateOverTime = rain * maxRainEmission;
                if (Camera.main) rainParticles.transform.position = Camera.main.transform.position + Vector3.up * 12f;
            }
        }
    }
}
