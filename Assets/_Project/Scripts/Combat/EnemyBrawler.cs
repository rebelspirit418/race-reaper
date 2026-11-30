using UnityEngine;

namespace RaceReaper.Combat
{
    /// <summary>
    /// Street enemy: approaches, circles, attacks with telegraphed hits, gets staggered and knocked back.
    /// Moves with a CharacterController and simple steering, so no baked NavMesh is required.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(Health))]
    public class EnemyBrawler : MonoBehaviour
    {
        public Transform target;
        public Animator animator;
        public float moveSpeed = 3.6f;
        public float attackRange = 1.6f;
        public float attackDamage = 8f;
        public float attackCooldown = 1.8f;
        public float telegraphTime = 0.4f;
        public float circleDistance = 3f;
        public float aggroRange = 25f;
        public int moneyOnKO = 60;
        public string playerTag = "Player";

        public bool IsKnockedOut => _health.IsDead;

        CharacterController _cc;
        Health _health;
        float _nextAttack;
        float _attackHitAt = -1f;
        float _vy;
        float _circleSign = 1f;
        Vector3 _knock;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _health = GetComponent<Health>();
            _health.Died += OnDied;
            _circleSign = Random.value < 0.5f ? -1f : 1f;
        }

        void Start()
        {
            if (!target) FindTarget();
            _nextAttack = Time.time + Random.Range(0.5f, attackCooldown);
        }

        void FindTarget()
        {
            var p = GameObject.FindGameObjectWithTag(playerTag);
            if (p) target = p.transform;
        }

        public void Knockback(Vector3 v) => _knock = v;

        void Update()
        {
            if (_health.IsDead) return;
            if (!target || !target.gameObject.activeInHierarchy) { FindTarget(); if (!target) return; }

            Vector3 move = Vector3.zero;
            if (_knock.sqrMagnitude > 0.01f)
            {
                move += _knock * 4f;
                _knock = Vector3.Lerp(_knock, Vector3.zero, 8f * Time.deltaTime);
            }

            Vector3 to = Vector3.ProjectOnPlane(target.position - transform.position, Vector3.up);
            float d = to.magnitude;

            if (_health.IsStunned) _attackHitAt = -1f;
            else if (_attackHitAt > 0f)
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
            }
            else if (d < aggroRange)
            {
                if (to.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 10f * Time.deltaTime);

                if (Time.time >= _nextAttack && d <= attackRange)
                {
                    if (animator) animator.SetTrigger("Attack");
                    Animation.AnimEvents.Fire(gameObject, "Attack");
                    _attackHitAt = Time.time + telegraphTime;
                    _nextAttack = Time.time + attackCooldown * Random.Range(0.8f, 1.3f);
                }
                else if (Time.time >= _nextAttack)
                    move += to.normalized * moveSpeed;                 // close in
                else
                {
                    // Hover at circle distance and strafe around the player.
                    Vector3 radial = to.normalized * (d - circleDistance);
                    Vector3 strafe = Vector3.Cross(Vector3.up, to.normalized) * _circleSign * moveSpeed * 0.5f;
                    move += Vector3.ClampMagnitude(radial, moveSpeed) + strafe;
                }
            }

            _vy = _cc.isGrounded ? -2f : _vy - 20f * Time.deltaTime;
            move.y = _vy;
            _cc.Move(move * Time.deltaTime);
            if (animator) animator.SetFloat("Speed", new Vector2(move.x, move.z).magnitude / moveSpeed);
        }

        void OnDied()
        {
            if (animator) animator.SetTrigger("Die");
            Core.PlayerProfile.AddMoney(moneyOnKO);
            Core.PlayerProfile.AddReputation(5);
            _cc.enabled = false;
            transform.rotation = Quaternion.Euler(90f, transform.eulerAngles.y, 0f); // fall over until real ragdolls exist
            transform.position += Vector3.down * 0.6f;
            Destroy(gameObject, 8f);
        }
    }
}
