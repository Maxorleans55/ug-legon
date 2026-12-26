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
        static bool touchJump, touchThrow;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { TouchMove = Vector2.zero; TouchSprint = false; CamDrag = Vector2.zero; touchJump = false; touchThrow = false; }

        public static void PressJump() { touchJump = true; }
        public static void PressThrow() { touchThrow = true; }

        /// True once per press: F, right mouse button, gamepad right shoulder or the on-screen Throw button.
        public static bool ThrowPressed()
        {
            bool t = touchThrow;
            touchThrow = false;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var m = Mouse.current;
            var g = Gamepad.current;
            if (k != null && k.fKey.wasPressedThisFrame) t = true;
            if (m != null && m.rightButton.wasPressedThisFrame) t = true;
            if (g != null && g.rightShoulder.wasPressedThisFrame) t = true;
#else
            if (Input.GetKeyDown(KeyCode.F) || Input.GetMouseButtonDown(1)) t = true;
#endif
            return t;
        }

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
            return (k != null && (k.leftShiftKey.isPressed || k.rightShiftKey.isPressed)) || (g != null && g.leftStickButton.isPressed);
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

        // ------------------------------------------------------------- shooter controls
        public static Vector2 MoveAxis()
        {
            Vector2 v = TouchMove;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null)
            {
                v.x += (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
                v.y += (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
            }
            var g = Gamepad.current;
            if (g != null) v += g.leftStick.ReadValue();
#else
            v.x += Input.GetAxisRaw("Horizontal"); v.y += Input.GetAxisRaw("Vertical");
#endif
            return Vector2.ClampMagnitude(v, 1f);
        }

        /// Mouse movement in pixels this frame plus the right stick scaled to match
        public static Vector2 LookDelta()
        {
            Vector2 d = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (m != null && Cursor.lockState == CursorLockMode.Locked) d += m.delta.ReadValue();
            var g = Gamepad.current;
            if (g != null) d += g.rightStick.ReadValue() * 900f * Time.unscaledDeltaTime;
#else
            if (Cursor.lockState == CursorLockMode.Locked) d += new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 10f;
#endif
            return d;
        }

        public static bool FireHeld()
        {
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current; var g = Gamepad.current;
            return (m != null && m.leftButton.isPressed && Cursor.lockState == CursorLockMode.Locked) || (g != null && g.rightTrigger.ReadValue() > 0.4f);
#else
            return Input.GetMouseButton(0) && Cursor.lockState == CursorLockMode.Locked;
#endif
        }

        public static bool AimHeld()
        {
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current; var g = Gamepad.current;
            return (m != null && m.rightButton.isPressed) || (g != null && g.leftTrigger.ReadValue() > 0.4f);
#else
            return Input.GetMouseButton(1);
#endif
        }

        public static bool ReloadPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current; var g = Gamepad.current;
            return (k != null && k.rKey.wasPressedThisFrame) || (g != null && g.buttonWest.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.R);
#endif
        }

        public static bool GrenadePressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current; var g = Gamepad.current;
            return (k != null && k.gKey.wasPressedThisFrame) || (g != null && g.rightShoulder.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.G);
#endif
        }

        public static bool CrouchHeld()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current; var g = Gamepad.current;
            return (k != null && (k.cKey.isPressed || k.leftCtrlKey.isPressed)) || (g != null && g.buttonEast.isPressed);
#else
            return Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl);
#endif
        }

        /// 1, 2, 3 pick a weapon; the mouse wheel or gamepad Y cycles. Returns -1 for none, 99 for next.
        public static int WeaponPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current;
            if (k != null)
            {
                if (k.digit1Key.wasPressedThisFrame) return 0;
                if (k.digit2Key.wasPressedThisFrame) return 1;
                if (k.digit3Key.wasPressedThisFrame) return 2;
            }
            if (m != null && Mathf.Abs(m.scroll.ReadValue().y) > 0.1f) return 99;
            if (g != null && g.buttonNorth.wasPressedThisFrame) return 99;
#else
            if (Input.GetKeyDown(KeyCode.Alpha1)) return 0;
            if (Input.GetKeyDown(KeyCode.Alpha2)) return 1;
            if (Input.GetKeyDown(KeyCode.Alpha3)) return 2;
            if (Mathf.Abs(Input.mouseScrollDelta.y) > 0.1f) return 99;
#endif
            return -1;
        }

        public static bool ClickPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            return m != null && m.leftButton.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown(0);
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
