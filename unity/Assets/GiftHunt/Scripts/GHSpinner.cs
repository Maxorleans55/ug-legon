// Gift Hunt - turns props such as the Ferris wheel, carousel and windmill blades.
using UnityEngine;

namespace GiftHunt
{
    public class GHSpinner : MonoBehaviour
    {
        public Vector3 axis = Vector3.up;
        public float degreesPerSecond = 20f;
        public Transform[] keepUpright;   // e.g. Ferris wheel cabins

        void Update()
        {
            transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
            if (keepUpright != null) foreach (var t in keepUpright) if (t != null) t.rotation = Quaternion.identity;
        }
    }
}
