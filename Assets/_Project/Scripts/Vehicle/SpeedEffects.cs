using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RaceReaper.Vehicle
{
    /// <summary>
    /// 2000s racer speed feel: camera motion blur, a touch of lens distortion and chromatic fringe that grow
    /// with speed, extra kick while nitro burns. Drives a runtime copy of the global post-processing profile.
    /// </summary>
    public class SpeedEffects : MonoBehaviour
    {
        public Volume volume;
        public float blurStartKmh = 90f, blurFullKmh = 260f;
        public float maxBlur = 0.55f, maxDistortion = -0.18f, maxFringe = 0.45f, baseFringe = 0.12f;

        MotionBlur _blur;
        LensDistortion _lens;
        ChromaticAberration _fringe;
        Player.VehicleSwitcher _switcher;
        float _k;

        void Start()
        {
            if (!volume) volume = FindFirstObjectByType<Volume>();
            if (!volume) { enabled = false; return; }
            var p = volume.profile;   // instantiates a runtime copy
            p.TryGet(out _blur); p.TryGet(out _lens); p.TryGet(out _fringe);
            _switcher = FindFirstObjectByType<Player.VehicleSwitcher>();
        }

        void Update()
        {
            var car = _switcher && _switcher.InCar ? _switcher.currentCar : null;
            float target = 0f;
            if (car)
            {
                target = Mathf.InverseLerp(blurStartKmh, blurFullKmh, car.SpeedKmh);
                if (car.NitroActive) target = Mathf.Min(1f, target + 0.35f);
            }
            _k = Mathf.Lerp(_k, target, 3f * Time.deltaTime);
            if (_blur) _blur.intensity.value = maxBlur * _k;
            if (_lens) _lens.intensity.value = maxDistortion * _k;
            if (_fringe) _fringe.intensity.value = Mathf.Lerp(baseFringe, maxFringe, _k);
        }
    }
}
