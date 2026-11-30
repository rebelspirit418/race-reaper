using RaceReaper.Vehicle;
using UnityEngine;

namespace RaceReaper.Heat
{
    /// <summary>Police spike strip: puncture tires (less grip, lower top speed) for a while.</summary>
    [RequireComponent(typeof(Collider))]
    public class SpikeStrip : MonoBehaviour
    {
        public float duration = 20f;
        public float lifetime = 60f;

        void Reset() => GetComponent<Collider>().isTrigger = true;
        void Start() => Destroy(gameObject, lifetime);

        void OnTriggerEnter(Collider other)
        {
            var car = other.GetComponentInParent<CarController>();
            if (!car || car.GetComponent<PursuitAI>()) return;
            var flat = car.GetComponent<FlatTires>() ?? car.gameObject.AddComponent<FlatTires>();
            flat.Puncture(duration);
        }
    }
}
