// Gift Hunt - blocky characters built from primitives, with procedural motion
// (gait bob and roll, limb swing, lean and bank, squash and stretch, idle breathing, a lagging hat pom-pom).
using UnityEngine;

namespace GiftHunt
{
    public class GHCharacter
    {
        public Transform root, body, legL, legR, armL, armR, head, pom;
        float phase, amp, lean, bank, squashT = 1f, breathe, yawPrev;
        Vector3 velPrev;
        Quaternion pomRot = Quaternion.identity;

        // Tuning (floor values: ~2.5 Hz gait at full speed, ~8 deg lean, ~5 deg bank, squash 0.85 / stretch 1.1)
        public float stepFreq = 2.6f, bobAmp = 0.06f, leanMax = 8f, bankMax = 5f;

        /// Builds a character standing on y=0 facing +z, about 1.8 m tall.
        public static GHCharacter Build(Transform parent, string name, Color coat, Color scarf, Color hat, Color skin, bool sack)
        {
            var c = new GHCharacter();
            var r = new GameObject(name).transform;
            r.SetParent(parent, false);
            c.root = r;
            c.body = new GameObject("Body").transform;
            c.body.SetParent(r, false);
            var mCoat = GHMat.Lit(coat);
            var mScarf = GHMat.Lit(scarf, 0.25f);
            var mPants = GHMat.Lit(new Color(0.11f, 0.13f, 0.2f));
            var mBoot = GHMat.Lit(new Color(0.23f, 0.14f, 0.08f));
            var mSkin = GHMat.Lit(skin);
            var mWhite = GHMat.Lit(new Color(0.95f, 0.95f, 0.95f));
            var mHat = GHMat.Lit(hat);
            var mEye = GHMat.Lit(new Color(0.07f, 0.07f, 0.07f));

            c.legL = Pivot(c.body, "LegL", new Vector3(-0.13f, 0.82f, 0f));
            c.legR = Pivot(c.body, "LegR", new Vector3(0.13f, 0.82f, 0f));
            foreach (var l in new[] { c.legL, c.legR })
            {
                GHMesh.Box(l, new Vector3(0, -0.38f, 0), new Vector3(0.2f, 0.72f, 0.22f), mPants, false);
                GHMesh.Box(l, new Vector3(0, -0.76f, 0.05f), new Vector3(0.23f, 0.14f, 0.34f), mBoot, false);
            }
            GHMesh.Box(c.body, new Vector3(0, 1.16f, 0), new Vector3(0.56f, 0.62f, 0.36f), mCoat, false);
            GHMesh.Box(c.body, new Vector3(0, 0.88f, 0), new Vector3(0.58f, 0.08f, 0.38f), mScarf, false);
            GHMesh.Box(c.body, new Vector3(0, 1.48f, 0), new Vector3(0.6f, 0.12f, 0.4f), mScarf, false);
            GHMesh.Box(c.body, new Vector3(0.15f, 1.3f, 0.21f), new Vector3(0.12f, 0.34f, 0.06f), mScarf, false);
            if (sack)
            {
                var s = GHMesh.Ball(c.body, new Vector3(0, 1.2f, -0.33f), 0.28f, GHMat.Lit(new Color(0.8f, 0.7f, 0.54f)));
                s.transform.localScale = new Vector3(0.56f, 0.66f, 0.46f);
                GHMesh.Box(c.body, new Vector3(0, 1.5f, -0.33f), new Vector3(0.16f, 0.1f, 0.16f), mScarf, false);
            }
            c.armL = Pivot(c.body, "ArmL", new Vector3(-0.36f, 1.42f, 0f));
            c.armR = Pivot(c.body, "ArmR", new Vector3(0.36f, 1.42f, 0f));
            foreach (var a in new[] { c.armL, c.armR })
            {
                GHMesh.Box(a, new Vector3(0, -0.26f, 0), new Vector3(0.16f, 0.52f, 0.18f), mCoat, false);
                GHMesh.Box(a, new Vector3(0, -0.54f, 0), new Vector3(0.16f, 0.1f, 0.16f), mWhite, false);
            }
            c.head = Pivot(c.body, "Head", new Vector3(0, 1.54f, 0));
            GHMesh.Box(c.head, new Vector3(0, 0.2f, 0), new Vector3(0.4f, 0.4f, 0.38f), mSkin, false);
            GHMesh.Box(c.head, new Vector3(-0.09f, 0.24f, 0.19f), new Vector3(0.07f, 0.07f, 0.02f), mEye, false);
            GHMesh.Box(c.head, new Vector3(0.09f, 0.24f, 0.19f), new Vector3(0.07f, 0.07f, 0.02f), mEye, false);
            GHMesh.Box(c.head, new Vector3(0, 0.42f, 0), new Vector3(0.45f, 0.09f, 0.43f), mWhite, false);
            var hatGo = GHMesh.MeshObj("Hat", c.head, GHMesh.Cone(10), mHat, new Vector3(0, 0.45f, -0.03f), new Vector3(0.21f, 0.48f, 0.21f));
            hatGo.transform.localRotation = Quaternion.Euler(-24f, 0, 0);
            c.pom = Pivot(c.head, "PomPivot", new Vector3(0, 0.84f, -0.18f));
            GHMesh.Ball(c.pom, new Vector3(0f, -0.03f, -0.07f), 0.08f, mWhite);
            foreach (var mr in r.GetComponentsInChildren<MeshRenderer>()) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return c;
        }

        static Transform Pivot(Transform parent, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        /// velocity: world velocity; grounded: on the floor; landed: first frame back on the floor.
        public void Animate(float dt, Vector3 velocity, float maxSpeed, bool grounded, bool landed)
        {
            if (dt <= 0f) return;
            var flat = new Vector3(velocity.x, 0f, velocity.z);
            float speedN = Mathf.Clamp01(flat.magnitude / Mathf.Max(0.1f, maxSpeed));
            // gait amplitude settles over ~0.3 s instead of freezing
            amp = Mathf.MoveTowards(amp, grounded ? speedN : 0f, dt / 0.3f);
            phase += dt * stepFreq * Mathf.Lerp(0.6f, 1f, speedN) * Mathf.PI * 2f;
            breathe += dt * 1.6f;
            float s = Mathf.Sin(phase);

            // lean into acceleration, bank into turns (both damped)
            var acc = (flat - new Vector3(velPrev.x, 0f, velPrev.z)) / dt;
            velPrev = velocity;
            var fwd = root.forward;
            float accF = Vector3.Dot(acc, fwd);
            float yaw = root.eulerAngles.y;
            float yawRate = Mathf.DeltaAngle(yawPrev, yaw) / dt;
            yawPrev = yaw;
            lean = Mathf.Lerp(lean, Mathf.Clamp(accF * 0.6f + speedN * 4f, -leanMax, leanMax), 1f - Mathf.Exp(-8f * dt));
            bank = Mathf.Lerp(bank, Mathf.Clamp(-yawRate * 0.02f * speedN, -bankMax, bankMax), 1f - Mathf.Exp(-8f * dt));

            if (landed) squashT = 0f;
            squashT = Mathf.Min(1f, squashT + dt / 0.12f);
            float sq = 1f - 0.15f * (1f - EaseOut(squashT));
            float stretch = !grounded && velocity.y > 0.5f ? 1.08f : 1f;
            body.localScale = new Vector3(1f + (1f - sq) * 0.7f, sq * stretch, 1f + (1f - sq) * 0.7f);

            if (grounded)
            {
                legL.localRotation = Quaternion.Euler(s * 38f * amp, 0, 0);
                legR.localRotation = Quaternion.Euler(-s * 38f * amp, 0, 0);
                armL.localRotation = Quaternion.Euler(-s * 34f * amp, 0, -4f);
                armR.localRotation = Quaternion.Euler(s * 34f * amp, 0, 4f);
                float bob = Mathf.Abs(Mathf.Sin(phase)) * bobAmp * amp + Mathf.Sin(breathe) * 0.008f * (1f - amp);
                body.localPosition = new Vector3(0f, bob, 0f);
            }
            else
            {
                legL.localRotation = Quaternion.Slerp(legL.localRotation, Quaternion.Euler(-30f, 0, 0), 1f - Mathf.Exp(-14f * dt));
                legR.localRotation = Quaternion.Slerp(legR.localRotation, Quaternion.Euler(18f, 0, 0), 1f - Mathf.Exp(-14f * dt));
                armL.localRotation = Quaternion.Slerp(armL.localRotation, Quaternion.Euler(-150f, 0, -10f), 1f - Mathf.Exp(-12f * dt));
                armR.localRotation = Quaternion.Slerp(armR.localRotation, Quaternion.Euler(-150f, 0, 10f), 1f - Mathf.Exp(-12f * dt));
            }
            float roll = Mathf.Sin(phase * 0.5f) * 2f * amp;
            body.localRotation = Quaternion.Euler(lean, 0f, bank + roll);
            head.localRotation = Quaternion.Euler(-lean * 0.5f + Mathf.Sin(breathe * 0.7f) * 1.5f * (1f - amp), 0f, 0f);

            // pom-pom lags behind the head (secondary motion)
            var target = Quaternion.Euler(-lean * 2.5f - speedN * 12f, 0f, -bank * 2f);
            pomRot = Quaternion.Slerp(pomRot, target, 1f - Mathf.Exp(-10f * dt));
            pom.localRotation = pomRot;
        }

        static float EaseOut(float t) { return 1f - (1f - t) * (1f - t); }
    }
}
