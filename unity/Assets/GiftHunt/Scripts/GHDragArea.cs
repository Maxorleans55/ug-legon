// Gift Hunt - full-screen invisible area behind the HUD: dragging on it turns the camera.
using UnityEngine;
using UnityEngine.EventSystems;

namespace GiftHunt
{
    public class GHDragArea : MonoBehaviour, IDragHandler
    {
        public void OnDrag(PointerEventData e) { GHInput.CamDrag += e.delta; }
    }
}
