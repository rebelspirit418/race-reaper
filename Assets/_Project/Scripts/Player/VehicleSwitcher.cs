using RaceReaper.Core;
using RaceReaper.Heat;
using RaceReaper.Vehicle;
using UnityEngine;

namespace RaceReaper.Player
{
    /// <summary>
    /// Enter/exit vehicles with one button. Switches control, camera and the heat target.
    /// Put on a manager object; assign the on-foot character and the cameras.
    /// </summary>
    public class VehicleSwitcher : MonoBehaviour
    {
        public OnFootController character;
        public CarController currentCar;
        public ChaseCamera carCamera;
        public OrbitCamera footCamera;
        public float enterRadius = 3.5f;
        public LayerMask vehicleMask = ~0;
        public float maxExitSpeedKmh = 25f;

        public bool InCar => currentCar && !character.gameObject.activeSelf;

        void Start()
        {
            if (currentCar) EnterCar(currentCar);
            else ExitToFoot(character.transform.position);
        }

        void Update()
        {
            if (!InputReader.InteractPressed) return;

            if (InCar)
            {
                if (currentCar.SpeedKmh > maxExitSpeedKmh) return;
                Vector3 side = currentCar.transform.position - currentCar.transform.right * 2f + Vector3.up * 0.2f;
                ExitToFoot(side);
            }
            else
            {
                var hits = Physics.OverlapSphere(character.transform.position, enterRadius, vehicleMask);
                float best = float.MaxValue;
                CarController found = null;
                foreach (var h in hits)
                {
                    var car = h.GetComponentInParent<CarController>();
                    if (!car || car.GetComponent<PursuitAI>()) continue;
                    var w = car.GetComponent<Wreckable>();
                    if (w && w.IsWrecked) continue;
                    float d = Vector3.Distance(character.transform.position, car.transform.position);
                    if (d < best) { best = d; found = car; }
                }
                if (found) EnterCar(found);
            }
        }

        public void ForceEnter(CarController car) => EnterCar(car);

        void EnterCar(CarController car)
        {
            currentCar = car;
            car.playerControlled = true;
            car.aiInput = null;
            character.gameObject.SetActive(false);
            if (carCamera) { carCamera.target = car; carCamera.gameObject.SetActive(true); }
            if (footCamera) footCamera.gameObject.SetActive(false);
            car.transform.root.tag = "Player";
            if (HeatSystem.Instance) HeatSystem.Instance.SetPlayer(car.transform);
            GameEvents.RaisePlayerEnteredVehicle(car.gameObject);
        }

        void ExitToFoot(Vector3 position)
        {
            if (currentCar)
            {
                currentCar.playerControlled = false;
                currentCar.transform.root.tag = "Untagged";
                GameEvents.RaisePlayerExitedVehicle(currentCar.gameObject);
            }
            character.gameObject.SetActive(true);
            character.Teleport(position, currentCar ? currentCar.transform.rotation : character.transform.rotation);
            character.transform.root.tag = "Player";
            if (carCamera) carCamera.gameObject.SetActive(false);
            if (footCamera) { footCamera.target = character.transform; footCamera.gameObject.SetActive(true); }
            if (HeatSystem.Instance) HeatSystem.Instance.SetPlayer(character.transform);
        }
    }
}
