// Gift Hunt - third-person follow camera.
// Follows the craft floor's framing (character on the lower third, FOV 55, position damping so it settles,
// yaw controlled by the player, not inherited from the character) and pulls in when a wall blocks the view.
// Cinemachine would be the paved choice; this hand-built rig avoids a package install the project can't do on its own.
using UnityEngine;

namespace GiftHunt
{
    public class GHCameraRig : MonoBehaviour
    {
        public Transform target;
        public float yaw, pitch = 18f, distance = 7f, minDistance = 3f, maxDistance = 14f;
        public float lookHeight = 1.9f, damping = 0.12f;
        public bool swoop;               // slower settle (used for the level intro)
        public float dragSensitivity = 0.22f;
        Camera cam;
        Vector3 smoothVel;
        float currentDist;
        int mask;
        float shakeAmp, shakeTime, shakeDur;

        /// Short camera shake (screen feedback for big pickups).
        public void Shake(float amplitude, float seconds) { shakeAmp = amplitude; shakeDur = shakeTime = seconds; }

        void Awake()
        {
            cam = GetComponent<Camera>();
            if (cam != null) cam.fieldOfView = 55f;
            mask = ~(1 << 2);           // everything except the "Ignore Raycast" layer (the player)
            currentDist = distance;
        }

        public void SnapBehind(float facingDeg)
        {
            yaw = facingDeg;
            pitch = 18f;
        }

        void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.deltaTime;

            // Player input: drag (mouse or finger), right stick / Q-E, scroll to zoom
            var drag = GHInput.CamDrag;
            GHInput.CamDrag = Vector2.zero;
            float scale = 1080f / Mathf.Max(1f, Screen.height);
            yaw += drag.x * dragSensitivity * scale;
            pitch = Mathf.Clamp(pitch - drag.y * dragSensitivity * scale * 0.7f, -5f, 65f);
            var look = GHInput.LookAxis();
            yaw += look.x * 120f * dt;
            pitch = Mathf.Clamp(pitch - look.y * 80f * dt, -5f, 65f);
            float z = GHInput.Zoom();
            if (Mathf.Abs(z) > 0.01f) distance = Mathf.Clamp(distance * (z > 0f ? 0.9f : 1.1f), minDistance, maxDistance);

            var pivot = target.position + Vector3.up * lookHeight;
            var dir = Quaternion.Euler(pitch, yaw, 0f) * Vector3.back;
            float want = distance;
            RaycastHit hit;
            if (Physics.SphereCast(pivot, 0.3f, dir, out hit, distance, mask, QueryTriggerInteraction.Ignore))
                want = Mathf.Max(0.8f, hit.distance - 0.1f);
            // pull in fast, ease back out slowly
            currentDist = want < currentDist ? want : Mathf.Lerp(currentDist, want, 1f - Mathf.Exp(-3f * dt));
            var desired = pivot + dir * currentDist;
            float d = swoop ? 0.55f : damping;
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref smoothVel, d);
            transform.rotation = Quaternion.LookRotation(pivot + Vector3.up * 0.25f - transform.position, Vector3.up);
            if (shakeTime > 0f)
            {
                shakeTime -= dt;
                float k = shakeAmp * Mathf.Clamp01(shakeTime / Mathf.Max(0.01f, shakeDur));
                transform.position += new Vector3(Mathf.Sin(Time.time * 61f), Mathf.Sin(Time.time * 47f + 1f), 0f) * k;
            }
        }
    }
}
