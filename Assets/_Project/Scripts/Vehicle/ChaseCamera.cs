using UnityEngine;

namespace RaceReaper.Vehicle
{
    /// <summary>Classic racing chase camera: lags behind, widens FOV with speed and nitro, shakes on impacts.</summary>
    [RequireComponent(typeof(Camera))]
    public class ChaseCamera : MonoBehaviour
    {
        public CarController target;
        public Vector3 offset = new Vector3(0f, 2.2f, -6f);
        public float followSharpness = 6f;
        public float rotationSharpness = 5f;
        public float baseFov = 60f;
        public float maxFovBoost = 18f;
        public float nitroFovBoost = 8f;
        public float shakeDecay = 4f;

        Camera _cam;
        float _shake;

        void Awake() => _cam = GetComponent<Camera>();

        public void Shake(float amount) => _shake = Mathf.Max(_shake, amount);

        void LateUpdate()
        {
            if (!target) return;
            Transform t = target.transform;

            Vector3 flatForward = Vector3.ProjectOnPlane(target.Body.linearVelocity.sqrMagnitude > 25f
                ? Vector3.Lerp(t.forward, target.Body.linearVelocity.normalized, 0.35f)
                : t.forward, Vector3.up).normalized;
            if (flatForward.sqrMagnitude < 0.01f) flatForward = t.forward;

            Quaternion yaw = Quaternion.LookRotation(flatForward, Vector3.up);
            Vector3 desiredPos = t.position + yaw * offset;
            transform.position = Vector3.Lerp(transform.position, desiredPos, 1f - Mathf.Exp(-followSharpness * Time.deltaTime));

            Quaternion look = Quaternion.LookRotation(t.position + Vector3.up * 1.0f - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime));

            float speed01 = Mathf.Clamp01(target.SpeedKmh / target.maxSpeedKmh);
            float fov = baseFov + maxFovBoost * speed01 + (target.NitroActive ? nitroFovBoost : 0f);
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, fov, 4f * Time.deltaTime);

            if (_shake > 0f)
            {
                transform.position += Random.insideUnitSphere * _shake * 0.15f;
                _shake = Mathf.MoveTowards(_shake, 0f, shakeDecay * Time.deltaTime);
            }
        }
    }
}
