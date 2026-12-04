// MX Mortem - platform compatibility layer (new file).
// Adds gamepad and touch input without changing any gameplay rule, scene, save or JSON.
// Desktop keyboard/mouse reads remain the original reads; everything here is inert unless
// a gamepad is connected or the build is running on a handheld/touch device.
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MXMortem
{
    public static class PlatformInput
    {
        public static bool GamepadActive { get; private set; }
        public static bool TouchUi { get; private set; }
        public static Vector2 LookDelta { get; private set; }

        // gamepad state, rebuilt every frame
        static Vector2 padMove, padLook;
        static bool padSprint, padCrouch, padInteract, padJump, padFlash, padGrapple, padCams, padPause;
        static bool padInteractDown, padJumpDown, padFlashDown, padGrappleDown, padCamsDown, padPauseDown;
        static bool padConfirmDown, padBackDown;
        static bool padUpDown, padDownDown, padLeftDown, padRightDown;

        // touch state, written by OnGUI and consumed by the same Inp wrapper
        static Vector2 touchMove, touchLook;
        static bool touchSprint, touchCrouch, touchInteract, touchGrapple, touchCams, touchPause;
        static bool touchInteractDown, touchGrappleDown, touchCamsDown, touchFlashDown, touchPauseDown, touchJumpDown;
        static bool touchConfirmDown, touchBackDown, touchUpDown, touchDownDown, touchLeftDown, touchRightDown;
        static int touchDigitDown = -1;
        public static bool TouchInteractHeld { get { return touchInteract; } }
        public static bool TouchSprintHeld { get { return touchSprint; } }
        public static bool TouchCrouchHeld { get { return touchCrouch; } }
        public static bool TouchGrappleHeld { get { return touchGrapple; } }
        public static bool TouchCamsHeld { get { return touchCams; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            // Desktop keyboard/mouse must not get a new running object. The bridge only
            // starts on a handheld/console, or when a gamepad is already connected.
            bool need = Application.isMobilePlatform || SystemInfo.deviceType == DeviceType.Handheld || SystemInfo.deviceType == DeviceType.Console;
#if ENABLE_INPUT_SYSTEM
            need |= Gamepad.current != null;
#endif
            if (!need) return;
            if (Object.FindObjectOfType<PlatformInputRunner>() != null) return;
            var go = new GameObject("PlatformInput");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<PlatformInputRunner>();
        }

        public static void Tick()
        {
            bool handheld = Application.isMobilePlatform || SystemInfo.deviceType == DeviceType.Handheld;
#if ENABLE_INPUT_SYSTEM
            TouchUi = handheld || (Touchscreen.current != null && Application.platform == RuntimePlatform.WebGLPlayer);
#else
            TouchUi = handheld;
#endif
            GamepadActive = false;
#if ENABLE_INPUT_SYSTEM
            var gp = Gamepad.current;
            if (gp != null)
            {
                GamepadActive = true;
                padMove = gp.leftStick.ReadValue();
                padMove = padMove.magnitude < 0.18f ? Vector2.zero : padMove;
                padLook = gp.rightStick.ReadValue();
                padLook = padLook.magnitude < 0.16f ? Vector2.zero : padLook;
                padSprint = gp.leftShoulder.isPressed || gp.leftTrigger.ReadValue() > 0.35f;
                padCrouch = gp.rightStickButton.isPressed;
                padInteract = gp.buttonSouth.isPressed;
                padJump = gp.buttonWest.isPressed;
                padFlash = gp.buttonNorth.isPressed;
                padGrapple = gp.rightShoulder.isPressed || gp.rightTrigger.ReadValue() > 0.35f;
                padCams = gp.selectButton.isPressed;
                padPause = gp.startButton.isPressed;
                padInteractDown = gp.buttonSouth.wasPressedThisFrame;
                padJumpDown = gp.buttonWest.wasPressedThisFrame;
                padFlashDown = gp.buttonNorth.wasPressedThisFrame;
                padGrappleDown = gp.rightShoulder.wasPressedThisFrame || gp.rightTrigger.wasPressedThisFrame;
                padCamsDown = gp.selectButton.wasPressedThisFrame;
                padPauseDown = gp.startButton.wasPressedThisFrame;
                padConfirmDown = gp.buttonSouth.wasPressedThisFrame;
                padBackDown = gp.buttonEast.wasPressedThisFrame;
                padUpDown = gp.dpad.up.wasPressedThisFrame;
                padDownDown = gp.dpad.down.wasPressedThisFrame;
                padLeftDown = gp.dpad.left.wasPressedThisFrame;
                padRightDown = gp.dpad.right.wasPressedThisFrame;
            }
            else
#endif
            {
                padMove = padLook = Vector2.zero;
                padSprint = padCrouch = padInteract = padJump = padFlash = padGrapple = padCams = padPause = false;
                padInteractDown = padJumpDown = padFlashDown = padGrappleDown = padCamsDown = padPauseDown = false;
                padConfirmDown = padBackDown = padUpDown = padDownDown = padLeftDown = padRightDown = false;
            }
            LookDelta = padLook * 2.2f + touchLook;
        }

        public static void ResetFrame()
        {
            touchLook = Vector2.zero;
            touchSprint = touchCrouch = touchInteract = touchGrapple = touchCams = touchPause = false;
            touchInteractDown = touchGrappleDown = touchCamsDown = touchFlashDown = touchPauseDown = touchJumpDown = false;
            touchConfirmDown = touchBackDown = touchUpDown = touchDownDown = touchLeftDown = touchRightDown = false;
            touchDigitDown = -1;
        }

        public static bool Held(K k)
        {
            if (GamepadActive)
            {
                switch (k)
                {
                    case K.W: return padMove.y > 0.28f;
                    case K.S: return padMove.y < -0.28f;
                    case K.D: return padMove.x > 0.28f;
                    case K.A: return padMove.x < -0.28f;
                    case K.Shift: return padSprint;
                    case K.Ctrl: return padCrouch;
                    case K.E: return padInteract;
                    case K.C: return padCams;
                    case K.P: case K.Tab: return padPause;
                }
            }
            if (TouchUi)
            {
                switch (k)
                {
                    case K.W: return touchMove.y > 0.28f;
                    case K.S: return touchMove.y < -0.28f;
                    case K.D: return touchMove.x > 0.28f;
                    case K.A: return touchMove.x < -0.28f;
                    case K.Shift: return touchSprint;
                    case K.Ctrl: return touchCrouch;
                    case K.E: return touchInteract;
                    case K.C: return touchCams;
                    case K.P: case K.Tab: return touchPause;
                }
            }
            return false;
        }

        public static bool Down(K k)
        {
            if (GamepadActive)
            {
                switch (k)
                {
                    case K.E: return padInteractDown;
                    case K.Space: return padJumpDown;
                    case K.F: return padFlashDown;
                    case K.C: return padCamsDown;
                    case K.P: case K.Tab: return padPauseDown;
                    case K.Enter: return padConfirmDown;
                    case K.Esc: return padBackDown;
                    case K.Up: return padUpDown;
                    case K.Down: return padDownDown;
                    case K.Left: return padLeftDown;
                    case K.Right: return padRightDown;
                }
            }
            if (TouchUi)
            {
                switch (k)
                {
                    case K.E: return touchInteractDown;
                    case K.Space: return touchJumpDown;
                    case K.F: return touchFlashDown;
                    case K.C: return touchCamsDown;
                    case K.P: case K.Tab: return touchPauseDown;
                    case K.Enter: return touchConfirmDown;
                    case K.Esc: return touchBackDown;
                    case K.Up: return touchUpDown;
                    case K.Down: return touchDownDown;
                    case K.Left: return touchLeftDown;
                    case K.Right: return touchRightDown;
                    case K.N0: return touchDigitDown == 0;
                    case K.N1: return touchDigitDown == 1;
                    case K.N2: return touchDigitDown == 2;
                    case K.N3: return touchDigitDown == 3;
                    case K.N4: return touchDigitDown == 4;
                    case K.N5: return touchDigitDown == 5;
                    case K.N6: return touchDigitDown == 6;
                    case K.N7: return touchDigitDown == 7;
                    case K.N8: return touchDigitDown == 8;
                    case K.N9: return touchDigitDown == 9;
                }
            }
            return false;
        }

        public static bool MouseDown(int b)
        {
            if (b == 1 && GamepadActive) return padGrappleDown;
            if (b == 1 && TouchUi) return touchGrappleDown;
            if (b == 0 && TouchUi) return touchConfirmDown;
            return false;
        }

        public static bool MouseHeld(int b)
        {
            if (b == 1 && GamepadActive) return padGrapple;
            if (b == 1 && TouchUi) return touchGrapple;
            return false;
        }

        // called by the touch overlay
        public static void SetTouchMove(Vector2 v) { touchMove = v.magnitude < 0.12f ? Vector2.zero : v; }
        public static void AddTouchLook(Vector2 v) { touchLook += v; }
        public static void TouchPress(int action)
        {
            switch (action)
            {
                case 0: touchInteract = true; touchInteractDown = true; break;
                case 1: touchSprint = true; break;
                case 2: touchCrouch = true; break;
                case 3: touchGrapple = true; touchGrappleDown = true; break;
                case 4: touchFlashDown = true; break;
                case 5: touchCams = true; touchCamsDown = true; break;
                case 6: touchPause = true; touchPauseDown = true; break;
                case 7: touchJumpDown = true; break;
                case 8: touchConfirmDown = true; break;
                case 9: touchBackDown = true; break;
                case 10: touchUpDown = true; break;
                case 11: touchDownDown = true; break;
                case 12: touchLeftDown = true; break;
                case 13: touchRightDown = true; break;
                case 14: case 15: case 16: case 17: case 18: case 19: case 20: case 21: case 22: case 23:
                    touchDigitDown = action - 14; break;
            }
        }
        public static void TouchRelease(int action)
        {
            switch (action)
            {
                case 0: touchInteract = false; break;
                case 1: touchSprint = false; break;
                case 2: touchCrouch = false; break;
                case 3: touchGrapple = false; break;
                case 5: touchCams = false; break;
                case 6: touchPause = false; break;
            }
        }
    }

    public class PlatformInputRunner : MonoBehaviour
    {
        static Texture2D dot;
        bool dragging;
        Vector2 dragStart;
        Vector2 joystick;
        float scale = 1f;
        readonly bool[] heldLast = new bool[32];

        void Awake() { Application.targetFrameRate = 60; }
        void Update() { PlatformInput.Tick(); }
        void LateUpdate() { PlatformInput.ResetFrame(); }

        void OnGUI()
        {
            if (!PlatformInput.TouchUi) return;
            scale = Mathf.Clamp(Screen.height / 900f, 0.65f, 1.6f);
            Rect safe = Screen.safeArea;
            float margin = 18f * scale;
            float joy = 132f * scale;
            Rect joyRect = new Rect(safe.x + margin, Screen.height - safe.y - safe.height + margin + joy, joy, joy);
            // Note: GUI y is top-down; convert the bottom-safe area explicitly.
            float bottom = Screen.height - safe.y;
            joyRect = new Rect(safe.x + margin, bottom - joy - margin, joy, joy);

            DrawJoystick(joyRect);
            DrawLook(safe, bottom);
            DrawButtons(safe, bottom);
        }

        void DrawJoystick(Rect r)
        {
            if (dot == null) dot = MakeDot();
            GUI.color = new Color(1f, 1f, 1f, 0.22f);
            GUI.DrawTexture(r, dot, ScaleMode.StretchToFill);
            GUI.color = Color.white;
            Rect knob = new Rect(r.center.x - 20f * scale, r.center.y - 20f * scale, 40f * scale, 40f * scale);
            GUI.DrawTexture(knob, dot, ScaleMode.StretchToFill);
            Event e = Event.current;
            if (e.type == EventType.MouseDown && r.Contains(e.mousePosition)) { dragging = true; dragStart = e.mousePosition; }
            if (dragging && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                Vector2 d = (e.mousePosition - r.center) / (r.width * 0.42f);
                d = Vector2.ClampMagnitude(d, 1f);
                joystick = d;
                PlatformInput.SetTouchMove(d);
                if (e.type == EventType.MouseUp) { dragging = false; joystick = Vector2.zero; PlatformInput.SetTouchMove(Vector2.zero); }
                e.Use();
            }
        }

        void DrawLook(Rect safe, float bottom)
        {
            Rect look = new Rect(Screen.width * 0.38f, Screen.height * 0.12f, Screen.width * 0.58f, bottom - Screen.height * 0.25f);
            Event e = Event.current;
            if (e.type == EventType.MouseDrag && look.Contains(e.mousePosition))
            {
                PlatformInput.AddTouchLook(e.delta * 0.035f);
                e.Use();
            }
        }

        void DrawButtons(Rect safe, float bottom)
        {
            float b = 62f * scale;
            float gap = 10f * scale;
            float x = Screen.width - safe.x - safe.width + safe.width - b - 24f * scale;
            float y = bottom - b - 24f * scale;
            TouchButton(new Rect(x, y - (b + gap) * 0, b, b), "E", 0);
            TouchButton(new Rect(x - (b + gap), y, b, b), "GRAB", 3);
            TouchButton(new Rect(x, y - (b + gap), b, b), "SPRINT", 1);
            TouchButton(new Rect(x - (b + gap), y - (b + gap), b, b), "CROUCH", 2);
            TouchButton(new Rect(x - (b + gap) * 2f, y, b, b), "LIGHT", 4);
            TouchButton(new Rect(x - (b + gap) * 2f, y - (b + gap), b, b), "CAMS", 5);
            TouchButton(new Rect(x, y - (b + gap) * 2f, b, b), "PAUSE", 6);
            TouchButton(new Rect(x - (b + gap), y - (b + gap) * 2f, b, b), "JUMP", 7);
            TouchButton(new Rect(24f * scale, Screen.height - safe.y - b - 18f * scale, b, b), "OK", 8);
            TouchButton(new Rect(24f * scale + b + gap, Screen.height - safe.y - b - 18f * scale, b, b), "BACK", 9);
            TouchButton(new Rect(24f * scale, Screen.height * 0.45f, b, b), "UP", 10);
            TouchButton(new Rect(24f * scale, Screen.height * 0.45f + b + gap, b, b), "DOWN", 11);
            TouchButton(new Rect(24f * scale + b + gap, Screen.height * 0.45f, b, b), "LEFT", 12);
            TouchButton(new Rect(24f * scale + b + gap, Screen.height * 0.45f + b + gap, b, b), "RIGHT", 13);
            for (int i = 0; i < 10; i++)
                TouchButton(new Rect(Screen.width * 0.32f + i * (44f * scale), Screen.height - b - 12f * scale, 40f * scale, 40f * scale), i.ToString(), 14 + i);
        }

        void TouchButton(Rect r, string label, int action)
        {
            var style = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(13f * scale) };
            bool now = GUI.RepeatButton(r, label, style);
            if (now && !heldLast[action]) PlatformInput.TouchPress(action);
            else if (!now && heldLast[action]) PlatformInput.TouchRelease(action);
            heldLast[action] = now;
        }

        static Texture2D MakeDot()
        {
            var t = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float dx = x - 31.5f, dy = y - 31.5f;
                    float a = Mathf.Clamp01(1f - (Mathf.Sqrt(dx * dx + dy * dy) - 25f) / 6f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            return t;
        }
    }
}
