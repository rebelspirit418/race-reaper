using UnityEngine;

namespace RaceReaper.Heat
{
    public class Spin : MonoBehaviour
    {
        public float degreesPerSecond = 1400f;
        void Update() => transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.Self);
    }
}
