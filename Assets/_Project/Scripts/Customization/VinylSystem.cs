using System.Collections.Generic;
using RaceReaper.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RaceReaper.Customization
{
    /// <summary>
    /// Layered vinyls/decals on the car body using URP Decal Projectors (R1: many vinyls).
    /// Requires the Decal renderer feature enabled on the URP renderer asset.
    /// Vinyl textures live in a VinylLibrary; colors are recolored through the material's _BaseColor.
    /// </summary>
    public class VinylSystem : MonoBehaviour
    {
        public VinylLibrary library;
        public Transform leftSide, rightSide, hood, roof;   // projector anchors placed on the car prefab
        public Vector3 sideSize = new Vector3(4.2f, 1.2f, 0.6f);
        public int maxLayers = 20;

        readonly List<GameObject> _spawned = new List<GameObject>();

        public void Apply(List<VinylLayerData> layers)
        {
            Clear();
            if (!library) return;
            for (int i = 0; i < layers.Count && i < maxLayers; i++)
            {
                var layer = layers[i];
                var def = library.Find(layer.vinylId);
                if (def == null) continue;
                Spawn(def, layer, leftSide, i, false);
                if (layer.mirror) Spawn(def, layer, rightSide, i, true);
            }
        }

        void Spawn(VinylLibrary.Entry def, VinylLayerData layer, Transform side, int order, bool mirrored)
        {
            if (!side) return;
            var go = new GameObject($"Vinyl_{layer.vinylId}_{order}");
            go.transform.SetParent(side, false);
            float x = (layer.u - 0.5f) * sideSize.x * (mirrored ? -1f : 1f);
            float y = (layer.v - 0.5f) * sideSize.y;
            go.transform.localPosition = new Vector3(x, y, 0f);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, mirrored ? -layer.rotation : layer.rotation);

            var proj = go.AddComponent<DecalProjector>();
            var mat = new Material(def.material);
            if (ColorUtility.TryParseHtmlString(layer.colorHex, out var c)) mat.SetColor("_BaseColor", c);
            proj.material = mat;
            float s = def.baseSize * layer.scale;
            proj.size = new Vector3(s * def.aspect, s, sideSize.z);
            proj.drawDistance = 80f;
            proj.renderingLayerMask = uint.MaxValue;
            _spawned.Add(go);
        }

        public void Clear()
        {
            foreach (var g in _spawned) if (g) Destroy(g);
            _spawned.Clear();
        }
    }
}
