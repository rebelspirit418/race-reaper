using System.Collections;
using RaceReaper.Core;
using RaceReaper.Player;
using UnityEngine;

namespace RaceReaper.Combat
{
    [System.Serializable]
    public class AttackMove
    {
        public string id = "jab";
        public string animatorTrigger = "Light1";
        public float damage = 10f;
        public float range = 1.8f;
        public float radius = 0.9f;
        public float windup = 0.12f;
        public float recovery = 0.25f;
        public float stun = 0f;
        public float knockback = 2f;
    }

    /// <summary>
    /// Light/heavy string combos, grab-throw, auto-target nearest enemy, slow-motion finisher.
    /// Feeds hits into ComboMeter for rewards.
    /// </summary>
    [RequireComponent(typeof(OnFootController))]
    public class MeleeCombat : MonoBehaviour
    {
        public Animator animator;
        public ComboMeter combo;
        public LayerMask enemyMask = ~0;
        public float autoTargetRadius = 5f;

        public AttackMove[] lightString =
        {
            new AttackMove { id = "jab",   animatorTrigger = "Light1", damage = 8 },
            new AttackMove { id = "cross", animatorTrigger = "Light2", damage = 10 },
            new AttackMove { id = "hook",  animatorTrigger = "Light3", damage = 14, knockback = 4 },
        };
        public AttackMove[] heavyString =
        {
            new AttackMove { id = "kick",     animatorTrigger = "Heavy1", damage = 18, windup = 0.25f, recovery = 0.4f, stun = 0.5f },
            new AttackMove { id = "uppercut", animatorTrigger = "Heavy2", damage = 26, windup = 0.3f,  recovery = 0.5f, stun = 1f, knockback = 6 },
        };
        public AttackMove grabThrow = new AttackMove { id = "throw", animatorTrigger = "Grab", damage = 20, range = 1.4f, windup = 0.2f, recovery = 0.6f, stun = 1.5f, knockback = 8 };
        public AttackMove finisher = new AttackMove { id = "finisher", animatorTrigger = "Finisher", damage = 60, range = 2.2f, radius = 1.6f, windup = 0.4f, recovery = 0.8f, stun = 2f, knockback = 12 };

        [Header("Slow motion")]
        public float finisherTimeScale = 0.25f;
        public float finisherSlowDuration = 0.8f;

        OnFootController _move;
        Health _health;
        bool _busy;
        int _lightIndex, _heavyIndex;
        float _stringResetAt;

        void Awake()
        {
            _move = GetComponent<OnFootController>();
            _health = GetComponent<Health>();
            if (!combo) combo = GetComponent<ComboMeter>();
            if (_health) _health.Damaged += (_, __) => { if (combo) combo.Break(); };
        }

        void Update()
        {
            if (_busy || _move.IsDodging) return;
            if (Time.time > _stringResetAt) { _lightIndex = 0; _heavyIndex = 0; }

            if (InputReader.HeavyAttackPressed && combo && combo.FinisherReady)
                StartCoroutine(DoAttack(finisher, true));
            else if (InputReader.LightAttackPressed)
                StartCoroutine(DoAttack(lightString[_lightIndex++ % lightString.Length], false));
            else if (InputReader.HeavyAttackPressed)
                StartCoroutine(DoAttack(heavyString[_heavyIndex++ % heavyString.Length], false));
            else if (InputReader.GrabPressed)
                StartCoroutine(DoAttack(grabThrow, false));
        }

        IEnumerator DoAttack(AttackMove m, bool isFinisher)
        {
            _busy = true;
            _move.MovementLocked = true;
            FaceNearestEnemy();
            if (animator && !string.IsNullOrEmpty(m.animatorTrigger)) animator.SetTrigger(m.animatorTrigger);
            Animation.AnimEvents.Fire(gameObject, m.animatorTrigger);

            if (isFinisher) Time.timeScale = finisherTimeScale;
            yield return new WaitForSeconds(m.windup);

            Vector3 center = transform.position + Vector3.up + transform.forward * m.range * 0.6f;
            var hits = Physics.OverlapSphere(center, m.radius, enemyMask, QueryTriggerInteraction.Ignore);
            bool landed = false;
            foreach (var h in hits)
            {
                var hp = h.GetComponentInParent<Health>();
                if (!hp || hp == _health || hp.IsDead) continue;
                hp.TakeDamage(m.damage, gameObject, m.stun);
                var rb = h.attachedRigidbody;
                if (rb) rb.AddForce((h.transform.position - transform.position).normalized * m.knockback, ForceMode.VelocityChange);
                var enemy = hp.GetComponent<EnemyBrawler>();
                if (enemy) enemy.Knockback((hp.transform.position - transform.position).normalized * m.knockback);
                landed = true;
            }
            if (landed && combo) combo.RegisterHit(m.id);

            if (isFinisher)
            {
                yield return new WaitForSecondsRealtime(finisherSlowDuration);
                Time.timeScale = 1f;
                if (combo) combo.Cashout();
            }

            yield return new WaitForSeconds(m.recovery);
            _stringResetAt = Time.time + 0.6f;
            _move.MovementLocked = false;
            _busy = false;
        }

        void FaceNearestEnemy()
        {
            var cols = Physics.OverlapSphere(transform.position, autoTargetRadius, enemyMask, QueryTriggerInteraction.Ignore);
            Transform best = null; float bestD = float.MaxValue;
            foreach (var c in cols)
            {
                var hp = c.GetComponentInParent<Health>();
                if (!hp || hp == _health || hp.IsDead) continue;
                float d = (hp.transform.position - transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = hp.transform; }
            }
            if (best)
            {
                Vector3 dir = Vector3.ProjectOnPlane(best.position - transform.position, Vector3.up);
                if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(dir);
            }
        }

        void OnDisable() { Time.timeScale = 1f; }
    }
}
