using System;
using UnityEngine;

namespace RaceReaper.Customization
{
    public enum VinylCategory { Tribal, Flames, Stripes, Racing, Abstract, Graffiti, Symbols, Text, Sponsors }

    /// <summary>All vinyls available in the shop. Materials use the URP Decal shader.</summary>
    [CreateAssetMenu(menuName = "Race Reaper/Vinyl Library")]
    public class VinylLibrary : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string vinylId;
            public string displayName;
            public VinylCategory category;
            public Material material;
            public float baseSize = 1f;
            public float aspect = 1f;
            public int price = 300;
            public int reputationRequired;
        }

        public Entry[] vinyls;

        public Entry Find(string id) => Array.Find(vinyls, v => v.vinylId == id);
    }
}
