using RaceReaper.Vehicle;
using UnityEngine;

namespace RaceReaper.Races
{
    [RequireComponent(typeof(Collider))]
    public class RaceCheckpoint : MonoBehaviour
    {
        [HideInInspector] public RaceManager race;
        [HideInInspector] public int index;

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            var car = other.GetComponentInParent<CarController>();
            if (car && race) race.OnCheckpoint(this, car);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.4f, 0f, 0.5f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(Vector3.zero, new Vector3(14f, 4f, 1f));
        }
    }
}
