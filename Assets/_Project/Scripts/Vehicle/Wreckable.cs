using UnityEngine;

namespace RaceReaper.Vehicle
{
    /// <summary>Put on AI cars that can be taken down.</summary>
    public class Wreckable : MonoBehaviour
    {
        public bool isPolice;
        public GameObject wreckFx;
        public bool IsWrecked { get; private set; }

        public void Wreck(Vector3 impulse)
        {
            if (IsWrecked) return;
            IsWrecked = true;
            var rb = GetComponent<Rigidbody>();
            if (rb) rb.AddForce(impulse * rb.mass * 0.3f + Vector3.up * rb.mass * 4f, ForceMode.Impulse);
            var car = GetComponent<CarController>();
            if (car) { car.aiInput = null; car.playerControlled = false; }
            if (wreckFx) Instantiate(wreckFx, transform.position, Quaternion.identity);
            Destroy(gameObject, 15f);
        }
    }
}
