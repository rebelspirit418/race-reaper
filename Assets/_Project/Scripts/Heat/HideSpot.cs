using UnityEngine;

namespace RaceReaper.Heat
{
    /// <summary>Trigger volume (tunnel, parking garage, alley). While inside and unseen, the escape cooldown runs faster.</summary>
    [RequireComponent(typeof(Collider))]
    public class HideSpot : MonoBehaviour
    {
        public float heatReductionPerSecond = 10f;
        public string playerTag = "Player";

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerStay(Collider other)
        {
            if (!other.transform.root.CompareTag(playerTag)) return;
            var heat = HeatSystem.Instance;
            if (heat && heat.InPursuit && !heat.Spotted)
                heat.ReduceHeat(heatReductionPerSecond * Time.deltaTime);
        }
    }
}
