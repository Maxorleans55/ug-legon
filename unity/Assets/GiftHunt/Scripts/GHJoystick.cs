// Gift Hunt - on-screen joystick for touch screens.
using UnityEngine;
using UnityEngine.EventSystems;

namespace GiftHunt
{
    public class GHJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform knob;
        RectTransform area;

        void Awake() { area = GetComponent<RectTransform>(); }

        public void OnPointerDown(PointerEventData e) { OnDrag(e); }

        public void OnDrag(PointerEventData e)
        {
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out local)) return;
            float max = area.rect.width * 0.38f;
            var v = Vector2.ClampMagnitude(local, max);
            if (knob != null) knob.anchoredPosition = v;
            GHInput.TouchMove = v / max;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (knob != null) knob.anchoredPosition = Vector2.zero;
            GHInput.TouchMove = Vector2.zero;
        }

        void OnDisable() { GHInput.TouchMove = Vector2.zero; if (knob != null) knob.anchoredPosition = Vector2.zero; }
    }
}
