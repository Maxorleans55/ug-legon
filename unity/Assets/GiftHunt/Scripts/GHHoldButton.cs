// Gift Hunt - on-screen jump and sprint buttons.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GiftHunt
{
    public class GHHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public bool isJump;
        Image img;
        Color baseColor;

        void Awake() { img = GetComponent<Image>(); if (img != null) baseColor = img.color; }

        public void OnPointerDown(PointerEventData e)
        {
            if (isJump) GHInput.PressJump(); else GHInput.TouchSprint = true;
            if (img != null) img.color = baseColor * 1.6f;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!isJump) GHInput.TouchSprint = false;
            if (img != null) img.color = baseColor;
        }

        void OnDisable() { if (!isJump) GHInput.TouchSprint = false; }
    }
}
