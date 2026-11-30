using RaceReaper.Core;
using UnityEngine;

namespace RaceReaper.UI
{
    /// <summary>
    /// Full-screen city map (M): a top-down render of the whole map taken when it opens, district names,
    /// every map marker with a legend, and the player's arrow. Pauses the game while open.
    /// </summary>
    public class CityMap : MonoBehaviour
    {
        public int resolution = 1536;

        Camera _cam;
        RenderTexture _rt;
        Bounds _world;
        bool _open;
        Transform _player;

        static readonly (string name, string anchor)[] Districts =
        {
            ("DOWNTOWN", "City"), ("DOCKLANDS", "District - Docklands"), ("UPTOWN", "District - Uptown"), ("SOUTHSIDE", "District - Southside"),
        };

        void Start()
        {
            bool any = false;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.gameObject.name == "Road Surface" || r.gameObject.name == "Sidewalk")
                {
                    if (!any) { _world = r.bounds; any = true; } else _world.Encapsulate(r.bounds);
                }
            if (!any) _world = new Bounds(Vector3.zero, new Vector3(1000f, 10f, 1000f));
            _world.Expand(new Vector3(120f, 0f, 120f));
        }

        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            bool toggle = _open ? kb != null && (kb.mKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame) : InputReader.MapPressed;
            if (!toggle) return;
            if (!_open && !UiState.TryOpen(this)) return;
            _open = !_open;
            if (_open) { Render(); Time.timeScale = 0f; }
            else { UiState.Close(this); Time.timeScale = 1f; }
        }

        void Render()
        {
            if (!_rt) _rt = new RenderTexture(resolution, resolution, 24);
            if (!_cam)
            {
                _cam = new GameObject("City Map Camera").AddComponent<Camera>();
                _cam.orthographic = true;
                _cam.enabled = false;
                _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.backgroundColor = new Color(0.01f, 0.01f, 0.02f);
                _cam.farClipPlane = 2000f;
            }
            float half = Mathf.Max(_world.extents.x, _world.extents.z);
            _cam.orthographicSize = half;
            _cam.transform.SetPositionAndRotation(new Vector3(_world.center.x, 900f, _world.center.z), Quaternion.Euler(90f, 0f, 0f));
            _cam.targetTexture = _rt;
            _cam.Render();
            var p = GameObject.FindGameObjectWithTag("Player");
            _player = p ? p.transform : null;
        }

        Vector2 ToMap(Vector3 world, Rect r)
        {
            float half = _cam ? _cam.orthographicSize : 500f;
            float u = (world.x - _world.center.x) / (2f * half) + 0.5f, v = (world.z - _world.center.z) / (2f * half) + 0.5f;
            return new Vector2(r.x + u * r.width, r.y + (1f - v) * r.height);
        }

        void OnGUI()
        {
            if (!_open || !_rt) return;
            UiState.EnsureStyles();
            float w = Screen.width, h = Screen.height, k = h / 1080f;
            UiState.Fill(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.92f));
            float size = h * 0.86f;
            var r = new Rect((w - size) / 2f - 120 * k, (h - size) / 2f, size, size);
            var c = GUI.color; GUI.color = new Color(0.75f, 0.7f, 0.95f);
            GUI.DrawTexture(r, _rt);
            GUI.color = c;
            UiState.Fill(new Rect(r.x - 8 * k, r.y, 6 * k, r.height), UiState.Accent);

            UiState.Small.fontSize = Mathf.RoundToInt(26 * k);
            foreach (var (label, anchor) in Districts)
            {
                var go = GameObject.Find(anchor);
                if (!go) continue;
                var gen = go.GetComponent<World.CityGridGenerator>();
                Vector3 center = gen ? go.transform.position + new Vector3(gen.blocksX * (gen.blockSize + gen.roadWidth) / 2f, 0f, gen.blocksZ * (gen.blockSize + gen.roadWidth) / 2f) : go.transform.position;
                var m = ToMap(center, r);
                var a = UiState.Small.alignment; UiState.Small.alignment = TextAnchor.MiddleCenter;
                UiState.Shadowed(new Rect(m.x - 150 * k, m.y - 16 * k, 300 * k, 32 * k), label, UiState.Small, new Color(1f, 1f, 1f, 0.85f));
                UiState.Small.alignment = a;
            }
            foreach (var mk in MapMarker.All)
            {
                if (!mk) continue;
                var m = ToMap(mk.transform.position, r);
                float s = (mk.kind == MarkerKind.Boss ? 18 : 12) * k;
                UiState.Fill(new Rect(m.x - s / 2 - 2 * k, m.y - s / 2 - 2 * k, s + 4 * k, s + 4 * k), Color.black);
                UiState.Fill(new Rect(m.x - s / 2, m.y - s / 2, s, s), MapMarker.ColorOf(mk.kind));
            }
            if (_player)
            {
                var m = ToMap(_player.position, r);
                var old = GUI.matrix;
                GUIUtility.RotateAroundPivot(_player.eulerAngles.y, m);
                UiState.Fill(new Rect(m.x - 5 * k, m.y - 14 * k, 10 * k, 28 * k), Color.white);
                UiState.Fill(new Rect(m.x - 9 * k, m.y - 14 * k, 18 * k, 8 * k), Color.white);
                GUI.matrix = old;
            }

            // Legend.
            float lx = r.xMax + 40 * k, ly = r.y + 20 * k;
            UiState.Title.fontSize = Mathf.RoundToInt(40 * k);
            GUI.Label(new Rect(lx, ly, 400 * k, 50 * k), "ASHPORT", UiState.Title);
            ly += 70 * k;
            UiState.Small.fontSize = Mathf.RoundToInt(22 * k);
            foreach (MarkerKind kind in System.Enum.GetValues(typeof(MarkerKind)))
            {
                UiState.Fill(new Rect(lx, ly + 6 * k, 16 * k, 16 * k), MapMarker.ColorOf(kind));
                UiState.Shadowed(new Rect(lx + 28 * k, ly, 300 * k, 30 * k), kind.ToString().ToUpperInvariant(), UiState.Small, UiState.Ink);
                ly += 36 * k;
            }
            UiState.Shadowed(new Rect(lx, r.yMax - 40 * k, 360 * k, 30 * k), "[M] CLOSE", UiState.Small, UiState.Accent);
        }

        void OnDestroy() { if (_rt) _rt.Release(); }
    }
}
