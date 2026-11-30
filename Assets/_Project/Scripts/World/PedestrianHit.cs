using RaceReaper.Vehicle;
using UnityEngine;

namespace RaceReaper.World
{
    /// <summary>Trigger on a pedestrian: tells Pedestrians when a car runs into them.</summary>
    public class PedestrianHit : MonoBehaviour
    {
        public Pedestrians owner;

        void OnTriggerEnter(Collider other)
        {
            var car = other.GetComponentInParent<CarController>();
            if (car && owner) owner.OnHitByCar(GetComponent<Combat.Health>(), car);
        }
    }
}
