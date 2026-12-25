// Gift Hunt - keeps a world label turned toward the camera.
using UnityEngine;

namespace GiftHunt
{
    /// Keeps a world label turned toward the camera
    public class GHFaceCamera : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam != null) transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
        }
    }
}
