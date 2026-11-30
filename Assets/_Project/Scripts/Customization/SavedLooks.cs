using RaceReaper.Vehicle;
using UnityEngine;

namespace RaceReaper.Customization
{
    /// <summary>Applies the saved paint and neon from the profile when the player car spawns.</summary>
    [RequireComponent(typeof(CarCustomization), typeof(CarController))]
    public class SavedLooks : MonoBehaviour
    {
        void Start() => UI.GarageMenu.ApplyLooks(GetComponent<CarController>());
    }
}
