using RaceReaper.Core;
using RaceReaper.Economy;
using UnityEngine;

namespace RaceReaper.Player
{
    /// <summary>Applies the equipped outfit to the on-foot character (color/material until real clothing meshes exist).</summary>
    public class Wardrobe : MonoBehaviour
    {
        public Renderer[] bodyRenderers;
        MaterialPropertyBlock _mpb;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        void Start() => Apply();

        public void Equip(string clothingId)
        {
            if (!PlayerProfile.Data.ownedClothing.Contains(clothingId)) return;
            PlayerProfile.Data.equippedClothing = clothingId;
            PlayerProfile.Save();
            Apply();
        }

        public void Apply()
        {
            string hex = DefaultCatalog.ClothingHex(PlayerProfile.Data.equippedClothing);
            if (hex == null || !ColorUtility.TryParseHtmlString(hex, out var c)) return;
            _mpb ??= new MaterialPropertyBlock();
            foreach (var r in bodyRenderers)
            {
                if (!r) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, c);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
