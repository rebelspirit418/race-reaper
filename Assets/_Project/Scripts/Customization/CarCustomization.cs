using System;
using System.Collections.Generic;
using RaceReaper.Core;
using UnityEngine;

namespace RaceReaper.Customization
{
    [Serializable]
    public class SlotAnchor
    {
        public PartSlot slot;
        public Transform anchor;            // where the part mesh spawns
        public GameObject stockPart;        // disabled when an aftermarket part is installed
    }

    public enum PaintFinish { Gloss, Metallic, Pearl, Matte, Chrome }

    /// <summary>
    /// Carbon-era visual tuning: swap body parts per slot, paint with finishes, underglow, window tint.
    /// Body material must expose _BaseColor, _Metallic, _Smoothness (URP Lit does).
    /// </summary>
    public class CarCustomization : MonoBehaviour
    {
        public CarDefinition definition;
        public Renderer[] bodyRenderers;
        public int bodyMaterialIndex;
        public Renderer[] windowRenderers;
        public Light underglowLight;
        public SlotAnchor[] slots;

        readonly Dictionary<PartSlot, GameObject> _installed = new Dictionary<PartSlot, GameObject>();
        MaterialPropertyBlock _mpb;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        static readonly int SmoothId = Shader.PropertyToID("_Smoothness");

        void Awake() => _mpb = new MaterialPropertyBlock();

        public void SetPaint(Color color, PaintFinish finish)
        {
            (float metal, float smooth) = finish switch
            {
                PaintFinish.Gloss => (0.1f, 0.85f),
                PaintFinish.Metallic => (0.7f, 0.8f),
                PaintFinish.Pearl => (0.5f, 0.95f),
                PaintFinish.Matte => (0.0f, 0.25f),
                PaintFinish.Chrome => (1.0f, 0.98f),
                _ => (0.5f, 0.8f)
            };
            foreach (var r in bodyRenderers)
            {
                r.GetPropertyBlock(_mpb, bodyMaterialIndex);
                _mpb.SetColor(BaseColorId, color);
                _mpb.SetFloat(MetallicId, metal);
                _mpb.SetFloat(SmoothId, smooth);
                r.SetPropertyBlock(_mpb, bodyMaterialIndex);
            }
        }

        public void Install(PartDefinition part)
        {
            if (part.slot == PartSlot.Underglow)
            {
                if (underglowLight) { underglowLight.enabled = true; underglowLight.color = part.underglowColor; }
                return;
            }
            if (part.slot == PartSlot.WindowTint)
            {
                foreach (var r in windowRenderers)
                {
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetColor(BaseColorId, new Color(0.05f, 0.05f, 0.06f, Mathf.Lerp(0.3f, 0.95f, part.tint)));
                    r.SetPropertyBlock(_mpb);
                }
                return;
            }

            var anchor = Array.Find(slots, s => s.slot == part.slot);
            if (anchor == null || !anchor.anchor) { Debug.LogWarning($"No anchor for slot {part.slot} on {name}"); return; }

            Remove(part.slot);
            if (anchor.stockPart) anchor.stockPart.SetActive(false);
            if (part.prefab)
            {
                var go = Instantiate(part.prefab, anchor.anchor);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                _installed[part.slot] = go;
            }
        }

        public void Remove(PartSlot slot)
        {
            if (_installed.TryGetValue(slot, out var go) && go) Destroy(go);
            _installed.Remove(slot);
            var anchor = Array.Find(slots, s => s.slot == slot);
            if (anchor != null && anchor.stockPart) anchor.stockPart.SetActive(true);
        }

        /// <summary>Applies a saved setup from the profile.</summary>
        public void ApplySaved(OwnedCar saved, Func<string, PartDefinition> lookup)
        {
            if (ColorUtility.TryParseHtmlString(saved.paintHex, out var c))
                SetPaint(c, saved.metallic > 0.9f ? PaintFinish.Chrome : saved.metallic > 0.4f ? PaintFinish.Metallic : saved.smoothness < 0.4f ? PaintFinish.Matte : PaintFinish.Gloss);
            foreach (var id in saved.installedParts)
            {
                var p = lookup(id);
                if (p) Install(p);
            }
        }
    }
}
