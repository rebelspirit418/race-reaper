using RaceReaper.Combat;
using RaceReaper.Core;
using RaceReaper.Heat;
using UnityEngine;

namespace RaceReaper.Weapons
{
    /// <summary>
    /// On-foot firearms: G draws/holsters, LMB fires, RMB aims (tighter spread, camera zoom), R reloads.
    /// While a gun is drawn, melee is disabled. Hitscan, damages Health, raises heat.
    /// </summary>
    public class WeaponHandler : MonoBehaviour
    {
        public WeaponDefinition equipped;
        public Transform handSocket;
        public Transform muzzle;
        public MeleeCombat melee;
        public LayerMask hitMask = ~0;
        public float aimSpreadMultiplier = 0.35f;
        public AudioSource audioSource;

        public bool Drawn { get; private set; }
        public int Ammo { get; private set; }
        public bool Reloading { get; private set; }

        GameObject _model;
        float _nextShot, _reloadDoneAt;

        void Start() { if (equipped) Ammo = equipped.magazine; }

        public void Equip(WeaponDefinition w)
        {
            equipped = w;
            Ammo = w ? w.magazine : 0;
            if (Drawn) { Holster(); Draw(); }
        }

        void Update()
        {
            if (InputReader.DrawWeaponPressed && equipped) { if (Drawn) Holster(); else Draw(); }
            if (!Drawn || !equipped) return;

            if (InputReader.ReloadPressed && Ammo < equipped.magazine && !Reloading) Reload();
            if (Reloading)
            {
                if (Time.time >= _reloadDoneAt) { Ammo = equipped.magazine; Reloading = false; }
                return;
            }

            if (InputReader.FireHeld && Time.time >= _nextShot)
            {
                if (Ammo <= 0) { Reload(); return; }
                Fire();
            }
        }

        void Draw()
        {
            Drawn = true;
            if (melee) melee.enabled = false;
            if (equipped.modelPrefab && handSocket) _model = Instantiate(equipped.modelPrefab, handSocket);
        }

        void Holster()
        {
            Drawn = false;
            if (melee) melee.enabled = true;
            if (_model) Destroy(_model);
        }

        void Reload()
        {
            _reloadDoneAt = Time.time + equipped.reloadTime;
            Reloading = true;
        }

        void Fire()
        {
            _nextShot = Time.time + 1f / equipped.fireRate;
            Ammo--;
            var cam = Camera.main;
            Vector3 origin = cam ? cam.transform.position : transform.position + Vector3.up * 1.5f;
            Vector3 forward = cam ? cam.transform.forward : transform.forward;
            float spread = equipped.spreadDegrees * (InputReader.AimHeld ? aimSpreadMultiplier : 1f);

            // Turn the character toward the shot direction.
            Vector3 flat = Vector3.ProjectOnPlane(forward, Vector3.up);
            if (flat.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(flat);

            for (int i = 0; i < Mathf.Max(1, equipped.pellets); i++)
            {
                Vector3 dir = Quaternion.Euler(Random.Range(-spread, spread), Random.Range(-spread, spread), 0f) * forward;
                if (Physics.Raycast(origin, dir, out var hit, equipped.range, hitMask, QueryTriggerInteraction.Ignore))
                {
                    if (hit.transform.root == transform.root) continue;
                    var hp = hit.collider.GetComponentInParent<Health>();
                    if (hp) hp.TakeDamage(equipped.damage / Mathf.Max(1, equipped.pellets) * (equipped.pellets > 1 ? 2f : 1f), gameObject, equipped.stun);
                    if (hit.rigidbody) hit.rigidbody.AddForceAtPosition(dir * 5f, hit.point, ForceMode.Impulse);
                    if (equipped.impactFx) Destroy(Instantiate(equipped.impactFx, hit.point, Quaternion.LookRotation(hit.normal)), 3f);
                }
            }

            if (equipped.muzzleFx && muzzle) Destroy(Instantiate(equipped.muzzleFx, muzzle.position, muzzle.rotation, muzzle), 1f);
            if (audioSource && equipped.fireSound) audioSource.PlayOneShot(equipped.fireSound);
            Animation.AnimEvents.Fire(gameObject, "Fire");
            if (HeatSystem.Instance) HeatSystem.Instance.AddHeat(equipped.heatPerShot);
        }
    }
}
