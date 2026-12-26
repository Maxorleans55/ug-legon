// Campus Ops - a collider that passes bullet hits on to the soldier it belongs to (head = 2x damage).
using UnityEngine;

namespace GiftHunt
{
    public class GHHitbox : MonoBehaviour
    {
        public GHSoldier soldier;
        public float multiplier = 1f;
        public bool head;
    }
}
