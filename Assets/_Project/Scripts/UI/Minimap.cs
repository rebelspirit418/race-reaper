using RaceReaper.Heat;
using UnityEngine;

namespace RaceReaper.UI
{
    /// <summary>
    /// Top-down minimap (bottom-left): orthographic camera into a RenderTexture, rotating with the player,
    /// markers for races, bosses, garages, stores and the safehouse; red/blue flashing edge during pursuits.
    /// </summary>
    public class Minimap : MonoBehaviour
    {
        public float size = 220f;
        public float worldRadius = 140f;
        public float height = 250f;

        Camera _cam;
        RenderTexture _rt;
        Transform _player;
        Texture2D _dot;

        void Start()
        {
            _rt = new RenderTexture(512, 512, 16);
            var go = new GameObject("Minimap Camera");
            _cam = go.AddComponent<Camera>();
            _cam.orthographic = true;
            _cam.orthographicSize = worldRadius;
            _cam.targetTexture = _rt;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.02f, 0.02f, 0.04f);
            _cam.farClipPlane = height + 100f;
            _dot = Texture2D.whiteTexture;
        }

        void LateUpdate()
        {
            if (!_player || !_player.gameObject.activeInHierarchy)
            {
                var p = GameObject.FindGameObjectWithTag("Player");
                if (p) _player = p.transform; else return;
            }
            float yaw = _player.eulerAngles.y;
            _cam.transform.SetPositionAndRotation(_player.position + Vector3.up * height, Quaternion.Euler(90f, yaw, 0f));
        }

        void OnGUI()
        {
            if (!_player || UiState.AnyOpen) return;
            var r = new Rect(20, Screen.height - size - 20, size, size);
            var heat = HeatSystem.Instance;
            if (heat && heat.InPursuit)
            {
                GUI.color = Mathf.FloorToInt(Time.unscaledTime * 4f) % 2 == 0 ? Color.red : new Color(0.2f, 0.4f, 1f);
                GUI.DrawTexture(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), _dot);
            }
            GUI.color = Color.white;
            GUI.DrawTexture(r, _rt);

            float yaw = _player.eulerAngles.y * Mathf.Deg2Rad;
            foreach (var m in MapMarker.All)
            {
                Vector3 d = m.transform.position - _player.position;
                float x = d.x * Mathf.Cos(yaw) - d.z * Mathf.Sin(yaw);
                float z = d.x * Mathf.Sin(yaw) + d.z * Mathf.Cos(yaw);
                Vector2 v = new Vector2(x, z) / worldRadius;
                if (v.magnitude > 0.95f) v = v.normalized * 0.95f;    // pin to edge like a GPS arrow
                Vector2 c = r.center + new Vector2(v.x, -v.y) * (size / 2f);
                GUI.color = MapMarker.ColorOf(m.kind);
                GUI.DrawTexture(new Rect(c.x - 5, c.y - 5, 10, 10), _dot);
            }
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(r.center.x - 4, r.center.y - 7, 8, 14), _dot);
        }

        void OnDestroy() { if (_rt) _rt.Release(); }
    }
}
