// Gift Hunt - on-screen jump, sprint and throw buttons.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GiftHunt
{
    public class GHHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public bool isJump, isThrow;
        Image img;
        Color baseColor;

        void Awake() { img = GetComponent<Image>(); if (img != null) baseColor = img.color; }

        public void OnPointerDown(PointerEventData e)
        {
            if (isThrow) GHInput.PressThrow(); else if (isJump) GHInput.PressJump(); else GHInput.TouchSprint = true;
            if (img != null) img.color = baseColor * 1.6f;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!isJump && !isThrow) GHInput.TouchSprint = false;
            if (img != null) img.color = baseColor;
        }

        void OnDisable() { if (!isJump && !isThrow) GHInput.TouchSprint = false; }
    }
}
