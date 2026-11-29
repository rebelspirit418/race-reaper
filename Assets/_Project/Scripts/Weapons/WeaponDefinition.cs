using UnityEngine;

namespace RaceReaper.Weapons
{
    public enum WeaponClass { Melee, Pistol, Smg, Shotgun, Taser }

    [CreateAssetMenu(menuName = "Race Reaper/Weapon")]
    public class WeaponDefinition : ScriptableObject
    {
        public string weaponId;
        public string displayName;
        public WeaponClass weaponClass;
        public int price = 1500;
        public int reputationRequired;
        public float damage = 20f;
        public float fireRate = 4f;        // shots per second
        public int magazine = 12;
        public int pellets = 1;            // shotgun > 1
        public float spreadDegrees = 2f;
        public float range = 60f;
        public float reloadTime = 1.4f;
        public float stun;                 // taser
        public float heatPerShot = 4f;     // shooting raises police heat
        public GameObject modelPrefab;
        public AudioClip fireSound;
        public GameObject muzzleFx;
        public GameObject impactFx;
    }
}
