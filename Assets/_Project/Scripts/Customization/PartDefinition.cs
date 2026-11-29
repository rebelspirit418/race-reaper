using UnityEngine;

namespace RaceReaper.Customization
{
    [CreateAssetMenu(menuName = "Race Reaper/Part Definition")]
    public class PartDefinition : ScriptableObject
    {
        public string partId;
        public string displayName;
        public PartSlot slot;
        public int price;
        public int reputationRequired;
        public GameObject prefab;          // mesh replacing the slot (optional for paint-like parts)
        public Color underglowColor = Color.cyan;
        [Range(0f, 1f)] public float tint;
    }
}
