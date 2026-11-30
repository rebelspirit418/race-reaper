using RaceReaper.Core;
using UnityEngine;

namespace RaceReaper.Player
{
    /// <summary>Third-person on-foot movement (CharacterController). Camera-relative, sprint, jump, dodge roll.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class OnFootController : MonoBehaviour
    {
        public Transform cameraTransform;
        public Animator animator;
        public float walkSpeed = 3f;
        public float runSpeed = 6.5f;
        public float rotationSharpness = 12f;
        public float jumpHeight = 1.2f;
        public float gravity = -20f;
        public float dodgeDistance = 4f;
        public float dodgeDuration = 0.35f;

        public bool MovementLocked { get; set; }
        public bool IsDodging => _dodgeTimer > 0f;
        public Vector3 Velocity => _velocity;

        CharacterController _cc;
        Vector3 _velocity;
        float _dodgeTimer;
        Vector3 _dodgeDir;

        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int GroundedHash = Animator.StringToHash("Grounded");
        static readonly int DodgeHash = Animator.StringToHash("Dodge");

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (!cameraTransform && Camera.main) cameraTransform = Camera.main.transform;
        }

        void Update()
        {
            Vector2 input = MovementLocked ? Vector2.zero : InputReader.Move;
            Vector3 fwd = cameraTransform ? Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 move = fwd * input.y + right * input.x;

            if (_dodgeTimer > 0f)
            {
                _dodgeTimer -= Time.deltaTime;
                _cc.Move(_dodgeDir * (dodgeDistance / dodgeDuration) * Time.deltaTime);
            }
            else
            {
                float speed = InputReader.Sprint ? runSpeed : walkSpeed;
                _cc.Move(move * speed * Time.deltaTime);

                if (move.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(move),
                        1f - Mathf.Exp(-rotationSharpness * Time.deltaTime));

                if (!MovementLocked && InputReader.DodgePressed)
                {
                    _dodgeDir = move.sqrMagnitude > 0.01f ? move.normalized : -transform.forward;
                    _dodgeTimer = dodgeDuration;
                    if (animator) animator.SetTrigger(DodgeHash);
                    Animation.AnimEvents.Fire(gameObject, "Dodge");
                }
            }

            if (_cc.isGrounded)
            {
                if (_velocity.y < 0) _velocity.y = -2f;
                if (!MovementLocked && InputReader.JumpPressed) _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            _velocity.y += gravity * Time.deltaTime;
            _cc.Move(Vector3.up * _velocity.y * Time.deltaTime);

            if (animator)
            {
                animator.SetFloat(SpeedHash, move.magnitude * (InputReader.Sprint ? 1f : 0.5f));
                animator.SetBool(GroundedHash, _cc.isGrounded);
            }
        }

        public void Teleport(Vector3 pos, Quaternion rot)
        {
            _cc.enabled = false;
            transform.SetPositionAndRotation(pos, rot);
            _velocity = Vector3.zero;
            _cc.enabled = true;
        }
    }
}
