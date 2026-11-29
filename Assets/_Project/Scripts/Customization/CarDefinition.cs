using UnityEngine;

namespace RaceReaper.Customization
{
    public enum PartSlot { FrontBumper, RearBumper, SideSkirts, Spoiler, Hood, RoofScoop, Rims, Exhaust, Mirrors, Headlights, Taillights, Underglow, WindowTint }

    [CreateAssetMenu(menuName = "Race Reaper/Car Definition")]
    public class CarDefinition : ScriptableObject
    {
        public string carId;
        public string displayName;
        public int price;
        public GameObject prefab;
        [Header("Base stats (0..10)")]
        [Range(0, 10)] public int speed = 5;
        [Range(0, 10)] public int acceleration = 5;
        [Range(0, 10)] public int handling = 5;
        public PartDefinition[] compatibleParts;
    }
}
