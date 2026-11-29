using UnityEngine;
using UnityEngine.Events;

namespace RaceReaper.Hacking
{
    public enum HackType { TrafficLight, Camera, PoliceCar, Atm, Barrier, SteamPipe, Generic }

    /// <summary>
    /// Anything the phone can hack. Configure effects in the inspector (UnityEvent) or rely on the
    /// built-in effect for its type. Highlighted while the phone scan is active.
    /// </summary>
    public class Hackable : MonoBehaviour
    {
        public HackType type = HackType.Generic;
        public string displayName = "Device";
        public int pointsReward = 10;
        public int moneyReward;               // ATMs
        public float heatReduction;           // cameras
        public float cooldown = 30f;
        public int requiredHackLevel = 1;
        public Renderer highlightRenderer;
        public Color highlightColor = new Color(0.2f, 1f, 0.9f);
        public UnityEvent onHacked;

        public bool Available => Time.time >= _readyAt;
        float _readyAt;
        MaterialPropertyBlock _mpb;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        public void SetHighlighted(bool on)
        {
            if (!highlightRenderer) return;
            _mpb ??= new MaterialPropertyBlock();
            highlightRenderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(EmissionId, on && Available ? highlightColor * 2f : Color.black);
            highlightRenderer.SetPropertyBlock(_mpb);
        }

        public void Hack()
        {
            _readyAt = Time.time + cooldown;
            SetHighlighted(false);
            onHacked?.Invoke();
        }
    }
}
