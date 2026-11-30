using System.Collections.Generic;
using UnityEngine;

namespace RaceReaper.UI
{
    public enum MarkerKind { Race, Boss, Garage, Store, Safehouse, Atm, Objective }

    /// <summary>Registers a point of interest for the minimap/GPS.</summary>
    public class MapMarker : MonoBehaviour
    {
        public MarkerKind kind;
        public string label;
        public static readonly List<MapMarker> All = new List<MapMarker>();

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public static Color ColorOf(MarkerKind k) => k switch
        {
            MarkerKind.Race => new Color(1f, 0.3f, 0.8f),
            MarkerKind.Boss => new Color(1f, 0.15f, 0.15f),
            MarkerKind.Garage => new Color(0.3f, 0.9f, 1f),
            MarkerKind.Store => new Color(1f, 0.8f, 0.2f),
            MarkerKind.Safehouse => new Color(0.4f, 1f, 0.4f),
            MarkerKind.Atm => new Color(0.2f, 0.8f, 0.8f),
            _ => Color.white
        };
    }
}
