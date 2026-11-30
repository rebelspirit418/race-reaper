using UnityEngine;

namespace RaceReaper.Heat
{
    /// <summary>Circles above the player with a searchlight. Counts as a pursuer with line of sight from the air.</summary>
    public class PoliceHelicopter : MonoBehaviour
    {
        public Transform target;
        public float altitude = 45f;
        public float orbitRadius = 35f;
        public float speed = 28f;
        public Light searchlight;

        float _angle;

        void Update()
        {
            if (!target) return;
            _angle += speed / orbitRadius * Time.deltaTime;
            Vector3 goal = target.position + new Vector3(Mathf.Cos(_angle), 0f, Mathf.Sin(_angle)) * orbitRadius + Vector3.up * altitude;
            transform.position = Vector3.Lerp(transform.position, goal, 1.5f * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Vector3.ProjectOnPlane(target.position - transform.position, Vector3.up) + Vector3.down * 0.01f), 2f * Time.deltaTime);
            if (searchlight) searchlight.transform.rotation = Quaternion.LookRotation(target.position - searchlight.transform.position);
        }

        public static PoliceHelicopter Create(Transform target)
        {
            var go = new GameObject("Police Helicopter");
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Object.Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(go.transform, false);
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            body.transform.localScale = new Vector3(2.4f, 3.5f, 2.4f);
            var rotor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(rotor.GetComponent<Collider>());
            rotor.transform.SetParent(go.transform, false);
            rotor.transform.localPosition = Vector3.up * 1.6f;
            rotor.transform.localScale = new Vector3(11f, 0.08f, 0.5f);
            rotor.AddComponent<Spin>();
            var lightGo = new GameObject("Searchlight");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = Vector3.down * 1.4f;
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Spot; l.range = 90f; l.spotAngle = 22f; l.intensity = 40f; l.color = new Color(0.9f, 0.95f, 1f);
            var heli = go.AddComponent<PoliceHelicopter>();
            heli.target = target;
            heli.searchlight = l;
            go.transform.position = target.position + new Vector3(150f, 60f, 0f);
            return heli;
        }
    }
}
