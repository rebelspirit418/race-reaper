using System.Linq;
using RaceReaper.Core;
using RaceReaper.Customization;
using RaceReaper.Economy;
using RaceReaper.Vehicle;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RaceReaper.UI
{
    /// <summary>
    /// Garage / tuning shop (drive in, press E). Tabs: performance, paint, neon, vinyls, body kits, repair.
    /// Paint and neon apply live to the car. Everything is bought through ShopSystem.
    /// </summary>
    public class GarageMenu : ProximityMenu
    {
        public ShopCatalog catalog;
        static readonly ShopCategory[] Tabs = { ShopCategory.Performance, ShopCategory.Paint, ShopCategory.Underglow, ShopCategory.Vinyl, ShopCategory.BodyPart };
        int _tab;
        string _status;

        void Awake()
        {
            if (!catalog) catalog = DefaultCatalog.Create();
            openKey = UnityEngine.InputSystem.Key.E;
        }

        CarController PlayerCar()
        {
            var p = GameObject.FindGameObjectWithTag(playerTag);
            return p ? p.GetComponent<CarController>() : null;
        }

        Camera _showCam;
        Light _key, _rim;
        float _orbit;

        protected override void OnOpened()
        {
            _status = null;
            _orbit = 200f;
        }

        protected override void OnClosed()
        {
            if (_showCam) Destroy(_showCam.gameObject);
            if (_key) Destroy(_key.gameObject);
            if (_rim) Destroy(_rim.gameObject);
        }

        // Panel on the left so the car stays in view on the right, like a 2000s tuning shop.
        protected override Rect PanelRect => new Rect(40, 70, 600, Screen.height - 140);

        protected override void Update()
        {
            base.Update();
            if (!Open) return;
            var car = PlayerCar();
            if (!car) return;
            if (!_showCam)
            {
                _showCam = new GameObject("Garage Camera").AddComponent<Camera>();
                _showCam.depth = 40;
                _showCam.fieldOfView = 38f;
                _showCam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                _key = new GameObject("Garage Key Light").AddComponent<Light>();
                _key.type = LightType.Spot; _key.range = 20f; _key.spotAngle = 60f; _key.intensity = 30f; _key.color = new Color(1f, 0.95f, 0.9f);
                _rim = new GameObject("Garage Rim Light").AddComponent<Light>();
                _rim.type = LightType.Point; _rim.range = 9f; _rim.intensity = 6f; _rim.color = UiState.Accent;
            }
            // Slow turntable orbit; A/D or arrow keys spin it by hand.
            var kb = UnityEngine.InputSystem.Keyboard.current;
            float input = kb == null ? 0f : (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
            _orbit += (input != 0f ? input * 90f : 12f) * Time.unscaledDeltaTime;
            Vector3 c = car.transform.position + Vector3.up * 0.7f;
            Vector3 offset = Quaternion.Euler(0f, car.transform.eulerAngles.y + _orbit, 0f) * new Vector3(0f, 0.9f, -6.8f);
            // Frame the car right of centre so the panel does not cover it.
            Vector3 right = Quaternion.Euler(0f, car.transform.eulerAngles.y + _orbit, 0f) * Vector3.right;
            _showCam.transform.position = c + offset - right * 1.6f;
            _showCam.transform.rotation = Quaternion.LookRotation(c - right * 1.6f - _showCam.transform.position);
            _key.transform.position = c + Vector3.up * 6f + offset * 0.4f;
            _key.transform.rotation = Quaternion.LookRotation(c - _key.transform.position);
            _rim.transform.position = c - offset * 0.6f + Vector3.up * 1.2f;
        }

        protected override void DrawBody()
        {
            var car = PlayerCar();
            var profile = PlayerProfile.Data;
            GUILayout.Label($"${profile.money:N0}   REP {profile.reputation:N0}   Bosses {ShopSystem.BossesDefeated}/{GameRules.BossCount}", UiState.Text);
            if (!car) { GUILayout.Label("Bring your car inside.", UiState.Text); return; }

            GUILayout.BeginHorizontal();
            for (int i = 0; i < Tabs.Length; i++)
                if (GUILayout.Toggle(_tab == i, Tabs[i].ToString(), UiState.Button)) _tab = i;
            GUILayout.EndHorizontal();

            var dmg = car.GetComponent<CarDamage>();
            if (dmg && dmg.Health < dmg.maxHealth && GUILayout.Button($"Repair car  ${dmg.RepairCost}", UiState.Button))
                _status = dmg.TryRepair() ? "Repaired." : "Not enough money.";

            foreach (var item in catalog.items.Where(i => i.category == Tabs[_tab]))
            {
                bool owned = ShopSystem.IsOwned(item);
                bool unlocked = ShopSystem.IsUnlocked(item);
                GUILayout.BeginHorizontal();
                string lockText = unlocked ? "" : item.bossesRequired > ShopSystem.BossesDefeated ? $"  (beat {item.bossesRequired} bosses)" : $"  (rep {item.reputationRequired})";
                GUILayout.Label($"{item.displayName}  ${item.price:N0}{lockText}{(owned ? "  [owned]" : "")}", UiState.Text, GUILayout.Width(380));
                GUI.enabled = unlocked && !owned;
                if (GUILayout.Button("Buy", UiState.Button, GUILayout.Width(80)))
                {
                    var r = ShopSystem.Buy(item, car);
                    _status = r == PurchaseResult.Ok ? $"Installed {item.displayName}." : r.ToString();
                    if (r == PurchaseResult.Ok) ApplyLooks(car);
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            if (_status != null) GUILayout.Label(_status, UiState.Text);
        }

        public static void ApplyLooks(CarController car)
        {
            var saved = PlayerProfile.ActiveCar;
            var custom = car ? car.GetComponent<CarCustomization>() : null;
            if (saved == null || !custom) return;
            if (ColorUtility.TryParseHtmlString(saved.paintHex, out var paint)) custom.SetPaint(paint, PaintFinish.Metallic);
            if (custom.underglowLight && !string.IsNullOrEmpty(saved.underglowHex) && ColorUtility.TryParseHtmlString(saved.underglowHex, out var glow))
            {
                custom.underglowLight.enabled = true;
                custom.underglowLight.color = glow;
            }
        }
    }
}
