using RaceReaper.Combat;
using RaceReaper.Player;
using RaceReaper.UI;
using RaceReaper.Vehicle;
using UnityEngine;

namespace RaceReaper.Core
{
    /// <summary>
    /// What happens after BUSTED, a totaled car or a knock-out on foot: 2000s transition, player and car are
    /// moved back to the safehouse, car repaired, heat cleared. Also bootstraps a fresh profile with a starter car.
    /// </summary>
    public class RespawnSystem : MonoBehaviour
    {
        public Transform safehouse;
        public VehicleSwitcher switcher;
        public Health onFootHealth;

        void Awake() => Economy.ShopSystem.EnsureStarterCar();

        void OnEnable()
        {
            GameEvents.PlayerBusted += Respawn;
            if (onFootHealth) onFootHealth.Died += Respawn;
        }

        void OnDisable()
        {
            GameEvents.PlayerBusted -= Respawn;
            if (onFootHealth) onFootHealth.Died -= Respawn;
        }

        public void Respawn()
        {
            if (ScreenTransition.Instance) ScreenTransition.Instance.Play(TransitionStyle.StaticNoise, DoRespawn);
            else DoRespawn();
        }

        void DoRespawn()
        {
            if (!safehouse || !switcher || !switcher.currentCar) return;
            var car = switcher.currentCar;
            var rb = car.Body;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = safehouse.position;
            rb.rotation = safehouse.rotation;
            car.transform.SetPositionAndRotation(safehouse.position, safehouse.rotation);
            car.playerControlled = true;
            var dmg = car.GetComponent<CarDamage>();
            if (dmg) dmg.RepairFree();
            if (onFootHealth) onFootHealth.Revive();
            switcher.ForceEnter(car);
            if (Heat.HeatSystem.Instance) Heat.HeatSystem.Instance.ReduceHeat(100000f);
            PlayerProfile.Save();
        }
    }
}
