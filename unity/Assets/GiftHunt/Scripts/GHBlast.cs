// Legon Ops - expanding, fading explosion ball.
using UnityEngine;

namespace GiftHunt
{
    /// Expanding, fading explosion ball
    public class GHBlast : MonoBehaviour
    {
        float t;
        void Update()
        {
            t += Time.deltaTime;
            transform.localScale = Vector3.one * Mathf.Lerp(1f, 9f, t / 0.35f);
            var l = GetComponent<Light>();
            if (l != null) l.intensity = Mathf.Lerp(8f, 0f, t / 0.35f);
            if (t > 0.35f) Destroy(gameObject);
        }
    }
}
