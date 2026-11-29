using UnityEngine;
using UnityEngine.AI;

namespace RaceReaper.Combat
{
    /// <summary>
    /// Street enemy: approaches, circles, attacks with telegraphed hits. Gets staggered by damage.
    /// Uses NavMeshAgent (bake a NavMesh on the walkable areas).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(Health))]
    public class EnemyBrawler : MonoBehaviour
    {
        public Transform target;
        public Animator animator;
        public float attackRange = 1.6f;
        public float attackDamage = 8f;
        public float attackCooldown = 1.8f;
        public float telegraphTime = 0.4f;
        public float circleDistance = 3f;
        public string playerTag = "Player";

        NavMeshAgent _agent;
        Health _health;
        float _nextAttack;
        float _attackHitAt = -1f;
        Vector3 _knock;

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _health = GetComponent<Health>();
            _health.Died += OnDied;
        }

        void Start()
        {
            if (!target)
            {
                var p = GameObject.FindGameObjectWithTag(playerTag);
                if (p) target = p.transform;
            }
            _nextAttack = Time.time + Random.Range(0.5f, attackCooldown);
        }

        public void Knockback(Vector3 v) => _knock = v;

        void Update()
        {
            if (_health.IsDead || !target || !target.gameObject.activeInHierarchy) return;

            if (_knock.sqrMagnitude > 0.01f)
            {
                _agent.Move(_knock * Time.deltaTime * 4f);
                _knock = Vector3.Lerp(_knock, Vector3.zero, 8f * Time.deltaTime);
            }

            if (_health.IsStunned) { _agent.isStopped = true; _attackHitAt = -1f; return; }
            _agent.isStopped = false;

            float d = Vector3.Distance(transform.position, target.position);
            if (_attackHitAt > 0f)
            {
                if (Time.time >= _attackHitAt)
                {
                    _attackHitAt = -1f;
                    if (d <= attackRange + 0.4f)
                    {
                        var hp = target.GetComponentInParent<Health>();
                        if (hp) hp.TakeDamage(attackDamage, gameObject);
                    }
                }
                return;
            }

            if (Time.time >= _nextAttack && d <= attackRange)
            {
                _agent.isStopped = true;
                transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(target.position - transform.position, Vector3.up));
                if (animator) animator.SetTrigger("Attack");
                _attackHitAt = Time.time + telegraphTime;
                _nextAttack = Time.time + attackCooldown * Random.Range(0.8f, 1.3f);
                return;
            }

            // Approach when ready to attack, otherwise hover around the player.
            Vector3 dest = Time.time >= _nextAttack
                ? target.position
                : target.position + (transform.position - target.position).normalized * circleDistance;
            _agent.SetDestination(dest);
            if (animator) animator.SetFloat("Speed", _agent.velocity.magnitude / Mathf.Max(0.1f, _agent.speed));
        }

        void OnDied()
        {
            _agent.isStopped = true;
            if (animator) animator.SetTrigger("Die");
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            Destroy(gameObject, 6f);
        }
    }
}
