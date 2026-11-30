// Gift Hunt - the player: CharacterController movement relative to the camera, sprint with stamina,
// jump with coyote time and a jump buffer, and the blocky character's procedural animation.
using UnityEngine;

namespace GiftHunt
{
    [RequireComponent(typeof(CharacterController))]
    public class GHPlayer : MonoBehaviour
    {
        public float runSpeed = 9f, sprintSpeed = 14f, jumpHeight = 1.7f, gravity = -28f;
        public float stamina = 1f;
        public bool controlEnabled;
        public float cameraYaw;          // set by the camera rig every frame
        public bool dustyGround;         // campus dust instead of snow when landing
        public Vector3 Velocity { get { return vel; } }
        public bool Grounded { get { return grounded; } }

        CharacterController cc;
        GHCharacter rig;
        Vector3 vel;
        bool grounded, wasGrounded;
        float coyote, jumpBuffer;

        public void Init(GHCharacter character)
        {
            rig = character;
            cc = GetComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.38f;
            cc.center = new Vector3(0f, 0.92f, 0f);
            cc.stepOffset = 0.45f;
            cc.slopeLimit = 50f;
            cc.skinWidth = 0.05f;
        }

        public void Teleport(Vector3 pos, float facingDeg)
        {
            if (cc == null) cc = GetComponent<CharacterController>();
            cc.enabled = false;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, facingDeg, 0f);
            cc.enabled = true;
            vel = Vector3.zero;
            stamina = 1f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || cc == null || !cc.enabled) return;

            Vector2 input = controlEnabled ? GHInput.Move() : Vector2.zero;
            bool wantJump = GHInput.JumpPressed() && controlEnabled;
            float yawRad = cameraYaw * Mathf.Deg2Rad;
            var fwd = new Vector3(Mathf.Sin(yawRad), 0f, Mathf.Cos(yawRad));
            var right = new Vector3(fwd.z, 0f, -fwd.x);
            var move = fwd * input.y + right * input.x;
            bool moving = move.sqrMagnitude > 0.0025f;

            bool sprint = controlEnabled && moving && GHInput.Sprint() && stamina > 0.02f;
            stamina = Mathf.Clamp01(stamina + (sprint ? -0.32f : 0.22f) * dt);
            float speed = sprint ? sprintSpeed : runSpeed;

            // Ease into the target velocity: snappy on the ground, floaty in the air
            var target = move * speed;
            float k = 1f - Mathf.Exp(-(grounded ? 14f : 4f) * dt);
            vel.x = Mathf.Lerp(vel.x, target.x, k);
            vel.z = Mathf.Lerp(vel.z, target.z, k);

            // Jump: buffered presses and a short coyote window feel forgiving
            jumpBuffer = wantJump ? 0.15f : Mathf.Max(0f, jumpBuffer - dt);
            coyote = grounded ? 0.12f : Mathf.Max(0f, coyote - dt);
            if (jumpBuffer > 0f && coyote > 0f)
            {
                vel.y = Mathf.Sqrt(2f * -gravity * jumpHeight);
                jumpBuffer = 0f; coyote = 0f; grounded = false;
                GHSfx.Play("jump", 1f, 0.6f);
            }
            vel.y += gravity * dt;
            if (grounded && vel.y < 0f) vel.y = -2f;

            float landSpeed = vel.y;
            var flags = cc.Move(vel * dt);
            wasGrounded = grounded;
            grounded = (flags & CollisionFlags.Below) != 0 || cc.isGrounded;
            if ((flags & CollisionFlags.Above) != 0 && vel.y > 0f) vel.y = 0f;
            bool landed = grounded && !wasGrounded;
            if (landed && landSpeed < -7f) { GHSfx.Play("land", 1f, 0.5f); GHVfx.Land(transform.position, dustyGround); }

            // Face the direction of travel
            var flat = new Vector3(vel.x, 0f, vel.z);
            if (flat.sqrMagnitude > 0.2f)
            {
                var face = Quaternion.LookRotation(flat.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, face, 1f - Mathf.Exp(-14f * dt));
            }
            if (rig != null) rig.Animate(dt, vel, runSpeed, grounded, landed);
        }
    }
}
