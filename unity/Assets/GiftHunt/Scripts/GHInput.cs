// Gift Hunt - input from keyboard, gamepad, mouse and the on-screen touch controls.
// Works with the Input System package (the Universal 3D template's default) or the old Input Manager.
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace GiftHunt
{
    public static class GHInput
    {
        public static Vector2 TouchMove;      // set by the on-screen joystick
        public static bool TouchSprint;       // held on-screen sprint button
        public static Vector2 CamDrag;        // pixels dragged this frame (mouse or finger), consumed by the camera
        static bool touchJump;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { TouchMove = Vector2.zero; TouchSprint = false; CamDrag = Vector2.zero; touchJump = false; }

        public static void PressJump() { touchJump = true; }

        public static bool IsTouch()
        {
#if ENABLE_INPUT_SYSTEM
            return Application.isMobilePlatform || Touchscreen.current != null;
#else
            return Application.isMobilePlatform || Input.touchSupported;
#endif
        }

        public static Vector2 Move()
        {
            Vector2 m = TouchMove;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null)
            {
                m.x += (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
                m.y += (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
            }
            var g = Gamepad.current;
            if (g != null) m += g.leftStick.ReadValue();
#else
            m.x += Input.GetAxisRaw("Horizontal");
            m.y += Input.GetAxisRaw("Vertical");
#endif
            return Vector2.ClampMagnitude(m, 1f);
        }

        public static bool Sprint()
        {
            if (TouchSprint) return true;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var g = Gamepad.current;
            return (k != null && (k.leftShiftKey.isPressed || k.rightShiftKey.isPressed)) || (g != null && (g.leftStickButton.isPressed || g.rightTrigger.isPressed));
#else
            return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
        }

        /// True once per press. Call from one place per frame (the player).
        public static bool JumpPressed()
        {
            bool j = touchJump;
            touchJump = false;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var g = Gamepad.current;
            if (k != null && k.spaceKey.wasPressedThisFrame) j = true;
            if (g != null && g.buttonSouth.wasPressedThisFrame) j = true;
#else
            if (Input.GetKeyDown(KeyCode.Space)) j = true;
#endif
            return j;
        }

        public static bool PausePressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var g = Gamepad.current;
            return (k != null && (k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame)) || (g != null && g.startButton.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
#endif
        }

        public static bool MapPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var g = Gamepad.current;
            return (k != null && (k.mKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame)) || (g != null && g.selectButton.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.M) || Input.GetKeyDown(KeyCode.Tab);
#endif
        }

        public static bool NextTargetPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var g = Gamepad.current;
            return (k != null && k.nKey.wasPressedThisFrame) || (g != null && g.buttonNorth.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.N);
#endif
        }

        /// Camera turn from keys (Q/E) and the right stick, in "per second" units.
        public static Vector2 LookAxis()
        {
            Vector2 l = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null) l.x += (k.eKey.isPressed ? 1f : 0f) - (k.qKey.isPressed ? 1f : 0f);
            var g = Gamepad.current;
            if (g != null) l += g.rightStick.ReadValue();
#else
            l.x += (Input.GetKey(KeyCode.E) ? 1f : 0f) - (Input.GetKey(KeyCode.Q) ? 1f : 0f);
#endif
            return l;
        }

        public static float Zoom()
        {
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            return m != null ? Mathf.Clamp(m.scroll.ReadValue().y, -1f, 1f) : 0f;
#else
            return Mathf.Clamp(Input.mouseScrollDelta.y, -1f, 1f);
#endif
        }
    }
}
