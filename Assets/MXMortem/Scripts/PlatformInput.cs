// MX Mortem - platform compatibility layer (new file).
// Adds gamepad and true multi-touch input without changing any gameplay rule, scene, save or JSON.
// Desktop keyboard/mouse reads remain the original reads; everything here is inert unless
// a gamepad is connected or the build is running on a handheld/touch device.
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.EnhancedTouch;
#endif

namespace MXMortem
{
    public static class PlatformInput
    {
        public static bool GamepadActive { get; private set; }
        public static bool TouchUi { get; private set; }
        public static Vector2 LookDelta { get; private set; }

        // What the touch overlay should draw. The game/UI decides this as it draws; it is
        // presentation state only and never changes a rule.
        public const int OverlayGame = 0;      // joystick + look + action buttons
        public const int OverlayLook = 1;      // look/swipe only (generator pull + crank)
        public const int OverlayUi = 2;        // OK / BACK only (notes, keypad, boards)
        public const int OverlayHidden = 3;    // menus/title: IMGUI owns the screen
        public static int TouchOverlay { get; private set; } = OverlayHidden;
#if UNITY_EDITOR
        // Editor tests can exercise the touch path on a desktop without pretending the
        // build is mobile. Stripped from player builds.
        public static bool ForceTouchForTests;
#endif
        public static void SetTouchOverlay(int mode)
        {
            mode = Mathf.Clamp(mode, OverlayGame, OverlayHidden);
            if (mode != TouchOverlay) TouchOverlay = mode;
        }

        // gamepad state, rebuilt every frame
        static Vector2 padMove, padLook;
        static bool padSprint, padCrouch, padInteract, padJump, padFlash, padGrapple, padCams, padPause;
        static bool padInteractDown, padJumpDown, padFlashDown, padGrappleDown, padCamsDown, padPauseDown;
        static bool padConfirmDown, padBackDown;
        static bool padUpDown, padDownDown, padLeftDown, padRightDown;

        // menu-facing edges for PlatformUI; A also remains available as Enter when no
        // focused IMGUI control is consuming it.
        public static bool MenuConfirm { get { return padConfirmDown; } }
        public static bool MenuBack { get { return padBackDown; } }
        public static bool MenuUp { get { return padUpDown; } }
        public static bool MenuDown { get { return padDownDown; } }
        public static bool MenuLeft { get { return padLeftDown; } }
        public static bool MenuRight { get { return padRightDown; } }

        // touch state, written by touch-ID tracking and consumed by the same Inp wrapper
        static Vector2 touchMove, touchLook;
        static bool touchSprint, touchCrouch, touchInteract, touchGrapple, touchCams, touchPause;
        static bool touchInteractDown, touchGrappleDown, touchCamsDown, touchFlashDown, touchPauseDown, touchJumpDown;
        static bool touchConfirmDown, touchBackDown, touchUpDown, touchDownDown, touchLeftDown, touchRightDown;
        static int touchDigitDown = -1;

        // A browser can report Desktop even on a phone. WebGL has no native mobile flag, so
        // use the OS string as a fallback for the touch overlay and the mobile quality gate.
        public static bool BrowserHandheld
        {
            get
            {
                if (Application.platform != RuntimePlatform.WebGLPlayer) return false;
                string os = SystemInfo.operatingSystem;
                if (string.IsNullOrEmpty(os)) return false;
                os = os.ToLowerInvariant();
                // iPadOS in desktop mode reports Mac OS, but high-DPI Macs do too. Do
                // not guess from that: a real iPad touch is handled by the touch path
                // below, while every desktop Mac keeps its unchanged desktop UI.
                return os.Contains("android") || os.Contains("iphone") || os.Contains("ipad") || os.Contains("ios");
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
#if ENABLE_INPUT_SYSTEM
            EnhancedTouchSupport.Enable();
#endif
            // Desktop standalone keyboard/mouse must not get a new running object. The bridge
            // starts on handheld/console, when a gamepad is already connected, or in WebGL
            // (where a browser can attach a touchscreen or controller at any time).
            bool need = Application.isMobilePlatform || SystemInfo.deviceType == DeviceType.Handheld || SystemInfo.deviceType == DeviceType.Console;
#if ENABLE_INPUT_SYSTEM
            need |= Gamepad.current != null || Touchscreen.current != null;
            if (!deviceWatch) { deviceWatch = true; InputSystem.onDeviceChange += OnDeviceChange; }
#endif
            need |= Application.platform == RuntimePlatform.WebGLPlayer;
            if (need) EnsureRunner();
        }

#if ENABLE_INPUT_SYSTEM
        static bool deviceWatch;
        static void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            // A controller can be plugged in after the scene loaded. Start the bridge then so
            // menu focus and gamepad controls begin working without a restart.
            if (device is Gamepad && (change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected))
                EnsureRunner();
        }
#endif

        static void EnsureRunner()
        {
            if (Object.FindObjectOfType<PlatformInputRunner>() != null) return;
            var go = new GameObject("PlatformInput");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<PlatformInputRunner>();
        }

        public static void Tick()
        {
            bool handheld = Application.isMobilePlatform || SystemInfo.deviceType == DeviceType.Handheld || BrowserHandheld;
#if ENABLE_INPUT_SYSTEM
            var ts = Touchscreen.current;
            // Desktop browsers expose a WebGL touchscreen device even when the machine has
            // no touch screen. Show the overlay only on a handheld, or after a real touch
            // is down. A handheld without a touchscreen device still gets the pointer
            // fallback below, so the game is not left with no controls.
            bool touching = ts != null && ts.primaryTouch.press.isPressed;
            if (!touching && ts != null)
                for (int i = 0; i < ts.touches.Count; i++)
                    if (ts.touches[i].press.isPressed) { touching = true; break; }
            TouchUi = handheld || touching;
#if UNITY_EDITOR
            TouchUi |= ForceTouchForTests;
#endif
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

        // Only edges and the per-frame look delta reset here. Held touch actions are kept
        // until their finger ends, so a held movement/action does not flicker off between
        // LateUpdate and the next touch frame.
        public static void ResetFrame()
        {
            touchLook = Vector2.zero;
            touchInteractDown = touchGrappleDown = touchCamsDown = touchFlashDown = touchPauseDown = touchJumpDown = false;
            touchConfirmDown = touchBackDown = touchUpDown = touchDownDown = touchLeftDown = touchRightDown = false;
            touchDigitDown = -1;
        }

        public static void ClearTouchHeld()
        {
            touchMove = Vector2.zero;
            touchSprint = touchCrouch = touchInteract = touchGrapple = touchCams = touchPause = false;
            touchInteractDown = touchGrappleDown = touchCamsDown = touchFlashDown = touchPauseDown = touchJumpDown = false;
            touchConfirmDown = touchBackDown = touchUpDown = touchDownDown = touchLeftDown = touchRightDown = false;
            touchDigitDown = -1;
        }

        public static bool Held(K k)
        {
            // A hybrid device can have a pad and a touchscreen live at once: check both
            // instead of letting an idle pad shadow the touchscreen.
            if (GamepadActive)
            {
                switch (k)
                {
                    case K.W: if (padMove.y > 0.28f) return true; break;
                    case K.S: if (padMove.y < -0.28f) return true; break;
                    case K.D: if (padMove.x > 0.28f) return true; break;
                    case K.A: if (padMove.x < -0.28f) return true; break;
                    case K.Shift: if (padSprint) return true; break;
                    case K.Ctrl: if (padCrouch) return true; break;
                    case K.E: if (padInteract) return true; break;
                    case K.C: if (padCams) return true; break;
                    case K.P: case K.Tab: if (padPause) return true; break;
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
                    case K.E: if (padInteractDown) return true; break;
                    case K.Space: if (padJumpDown) return true; break;
                    case K.F: if (padFlashDown) return true; break;
                    case K.C: if (padCamsDown) return true; break;
                    case K.P: case K.Tab: if (padPauseDown) return true; break;
                    // A is the focused IMGUI button's activate key while a menu is on screen;
                    // the wrapper consumes it. Outside menus it behaves as confirm/Enter.
                    case K.Enter: if (padConfirmDown && !PlatformUI.MenuActive) return true; break;
                    case K.Esc: if (padBackDown) return true; break;
                    case K.Up: if (padUpDown) return true; break;
                    case K.Down: if (padDownDown) return true; break;
                    case K.Left: if (padLeftDown) return true; break;
                    case K.Right: if (padRightDown) return true; break;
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
            if (b == 1 && GamepadActive && padGrappleDown) return true;
            if (b == 1 && TouchUi && touchGrappleDown) return true;
            if (b == 0 && TouchUi && touchConfirmDown) return true;
            return false;
        }

        public static bool MouseHeld(int b)
        {
            if (b == 1 && GamepadActive && padGrapple) return true;
            if (b == 1 && TouchUi && touchGrapple) return true;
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
        float scale = 1f;
        Rect joyRect, lookRect;
        readonly Rect[] buttonRects = new Rect[32];
        readonly int[] buttonActions = new int[32];
        int buttonCount;

        // One touch ID per finger. The joystick, the look area and every action button can
        // be owned by different fingers at the same time.
        int joyTouch = -1, lookTouch = -1;
        Vector2 joystick;
        readonly int[] fingerAction = new int[32];
        readonly int[] fingerTouch = new int[32];
        readonly int[] actionHeld = new int[32];
        int overlaySeen = -1;
        bool qualityChecked;
        GUIStyle touchStyle;

        void Awake()
        {
            Application.targetFrameRate = 60;
            for (int i = 0; i < fingerAction.Length; i++) { fingerAction[i] = -1; fingerTouch[i] = -1; }
        }

        void Update()
        {
            ProcessTouches();
            PlatformInput.Tick();
            PlatformUI.Tick();
            if (!qualityChecked) qualityChecked = PlatformQuality.ApplyToGame(Game.I);
        }

        void LateUpdate() { PlatformInput.ResetFrame(); }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) ReleaseAllTouches();
        }

        void OnDisable() { ReleaseAllTouches(); }

        void ReleaseAllTouches()
        {
            for (int i = 0; i < fingerAction.Length; i++)
            {
                if (fingerAction[i] >= 0)
                {
                    int a = fingerAction[i];
                    if (actionHeld[a] > 0) actionHeld[a]--;
                    if (actionHeld[a] == 0) PlatformInput.TouchRelease(a);
                    fingerAction[i] = -1;
                }
                fingerTouch[i] = -1;
            }
            joyTouch = lookTouch = -1;
            joystick = Vector2.zero;
            PlatformInput.SetTouchMove(Vector2.zero);
            PlatformInput.ClearTouchHeld();
        }

#if ENABLE_INPUT_SYSTEM
        void ProcessTouches()
        {
            if (!PlatformInput.TouchUi) return;
            var ts = Touchscreen.current;
            if (ts == null)
            {
                // Some mobile browsers do not expose a Touchscreen device. Fall back to a
                // single pointer (the browser turns a touch into the primary mouse/pointer)
                // so buttons and the joystick still work; multi-touch stays unavailable.
                ProcessPointerFallback();
                return;
            }

            // A mode change (e.g. the generator's mouse panel opening) must not leave a
            // movement/action finger stuck down while the overlay changes shape.
            if (overlaySeen != PlatformInput.TouchOverlay)
            {
                overlaySeen = PlatformInput.TouchOverlay;
                ReleaseAllTouches();
            }

            for (int i = 0; i < ts.touches.Count; i++)
            {
                var t = ts.touches[i];
                int id = t.touchId.ReadValue();
                int slot = id & 31;
                Vector2 p = t.position.ReadValue();
                var phase = t.phase.ReadValue();

                if (phase == UnityEngine.InputSystem.TouchPhase.Began)
                    BeginTouch(slot, id, p);
                else if (phase == UnityEngine.InputSystem.TouchPhase.Moved ||
                         phase == UnityEngine.InputSystem.TouchPhase.Stationary)
                    MoveTouch(slot, id, p, t.delta.ReadValue());
                else if (phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                         phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                    EndTouch(slot, id);
            }
        }
#else
        void ProcessTouches() { }
#endif

        void ProcessPointerFallback()
        {
            // A touchscreen-less browser can still surface a pointer (mouse, pen, or a
            // browser-mapped touch). Use Pointer.current instead of Mouse.current so the
            // fallback is not dead when only a generic pointer exists.
            var pointer = Pointer.current;
            if (pointer == null) return;
            Vector2 p = pointer.position.ReadValue();
            // GUI coordinates grow downward; Input System pointer coordinates grow upward.
            p.y = Screen.height - p.y;
            bool down = pointer.press.isPressed;
            if (pointer.press.wasPressedThisFrame) BeginTouch(0, -1000, p);
            else if (down) MoveTouch(0, -1000, p, pointer.delta.ReadValue());
            else if (pointer.press.wasReleasedThisFrame) EndTouch(0, -1000);
        }

        void BeginTouch(int slot, int id, Vector2 p)
        {
            if (fingerTouch[slot] == id) return;
            fingerTouch[slot] = id;
            int mode = PlatformInput.TouchOverlay;
            if (mode == PlatformInput.OverlayHidden) return;

            // Buttons win over the look area; the joystick wins over look.
            for (int i = buttonCount - 1; i >= 0; i--)
            {
                if (!buttonRects[i].Contains(p)) continue;
                int a = buttonActions[i];
                fingerAction[slot] = a;
                if (actionHeld[a]++ == 0) PlatformInput.TouchPress(a);
                return;
            }

            // Ownership is first-touch-wins. A second finger in the same region must not
            // steal the stick/look from the finger already using it.
            if (mode == PlatformInput.OverlayGame && joyRect.Contains(p) && joyTouch < 0)
            {
                joyTouch = id;
                SetJoystick(p);
                return;
            }
            if ((mode == PlatformInput.OverlayGame || mode == PlatformInput.OverlayLook) &&
                lookRect.Contains(p) && lookTouch < 0)
            {
                lookTouch = id;
                return;
            }
        }

        void MoveTouch(int slot, int id, Vector2 p, Vector2 delta)
        {
            if (joyTouch == id)
            {
                SetJoystick(p);
                return;
            }
            if (lookTouch == id)
            {
                // GUI touch coordinates grow downward; Mouse.current.delta grows upward.
                PlatformInput.AddTouchLook(new Vector2(delta.x, -delta.y) * 0.035f);
                return;
            }
            // A finger that began on a button keeps that button until it lifts. This
            // prevents a small drift from silently switching actions mid-hold.
        }

        void EndTouch(int slot, int id)
        {
            if (joyTouch == id)
            {
                joyTouch = -1;
                joystick = Vector2.zero;
                PlatformInput.SetTouchMove(Vector2.zero);
            }
            if (lookTouch == id) lookTouch = -1;

            int a = fingerAction[slot];
            if (a >= 0 && fingerTouch[slot] == id)
            {
                if (actionHeld[a] > 0) actionHeld[a]--;
                if (actionHeld[a] == 0) PlatformInput.TouchRelease(a);
                fingerAction[slot] = -1;
            }
            if (fingerTouch[slot] == id) fingerTouch[slot] = -1;
        }

        void SetJoystick(Vector2 p)
        {
            Vector2 d = (p - joyRect.center) / (joyRect.width * 0.42f);
            d.y = -d.y;   // GUI down -> forward stick up
            joystick = Vector2.ClampMagnitude(d, 1f);
            PlatformInput.SetTouchMove(joystick);
        }

        void OnGUI()
        {
            if (!PlatformInput.TouchUi) return;
            int mode = PlatformInput.TouchOverlay;
            if (mode == PlatformInput.OverlayHidden) return;

            scale = Mathf.Clamp(Screen.height / 900f, 0.65f, 1.6f);
            Rect safe = Screen.safeArea;
            float top = Screen.height - safe.y - safe.height;       // GUI coordinates are top-down
            float bottom = Screen.height - safe.y;
            float margin = 18f * scale;
            float joy = 132f * scale;
            joyRect = new Rect(safe.x + margin, bottom - joy - margin, joy, joy);
            lookRect = mode == PlatformInput.OverlayLook
                ? new Rect(safe.x, top + margin, safe.width, bottom - top - margin * 2f)
                : new Rect(Screen.width * 0.36f, top + margin, Screen.width * 0.62f, bottom - top - margin * 2f);

            buttonCount = 0;
            if (mode == PlatformInput.OverlayGame)
            {
                DrawJoystick();
                DrawButtons(safe, bottom);
            }
            else if (mode == PlatformInput.OverlayUi)
            {
                DrawUiButtons(safe, bottom);
            }
        }

        void DrawJoystick()
        {
            if (dot == null) dot = MakeDot();
            GUI.color = new Color(1f, 1f, 1f, 0.22f);
            GUI.DrawTexture(joyRect, dot, ScaleMode.StretchToFill);
            GUI.color = Color.white;
            Rect knob = new Rect(joyRect.center.x - 20f * scale + joystick.x * joyRect.width * 0.32f,
                                 joyRect.center.y - 20f * scale - joystick.y * joyRect.height * 0.32f,
                                 40f * scale, 40f * scale);
            GUI.DrawTexture(knob, dot, ScaleMode.StretchToFill);
        }

        void DrawButtons(Rect safe, float bottom)
        {
            float b = 62f * scale;
            float gap = 10f * scale;
            float x = safe.x + safe.width - b - 24f * scale;
            float y = bottom - b - 24f * scale;
            TouchButton(new Rect(x, y, b, b), "E", 0);
            TouchButton(new Rect(x - (b + gap), y, b, b), "GRAB", 3);
            TouchButton(new Rect(x, y - (b + gap), b, b), "SPRINT", 1);
            TouchButton(new Rect(x - (b + gap), y - (b + gap), b, b), "CROUCH", 2);
            TouchButton(new Rect(x - (b + gap) * 2f, y, b, b), "LIGHT", 4);
            TouchButton(new Rect(x - (b + gap) * 2f, y - (b + gap), b, b), "CAMS", 5);
            TouchButton(new Rect(x, y - (b + gap) * 2f, b, b), "PAUSE", 6);
            TouchButton(new Rect(x - (b + gap), y - (b + gap) * 2f, b, b), "JUMP", 7);
            TouchButton(new Rect(safe.x + 18f * scale, topOfSafe(safe, bottom) - b - 18f * scale, b, b), "OK", 8);
            TouchButton(new Rect(safe.x + 18f * scale + b + gap, topOfSafe(safe, bottom) - b - 18f * scale, b, b), "BACK", 9);
            TouchButton(new Rect(safe.x + 18f * scale, Screen.height * 0.45f, b, b), "UP", 10);
            TouchButton(new Rect(safe.x + 18f * scale, Screen.height * 0.45f + b + gap, b, b), "DOWN", 11);
            TouchButton(new Rect(safe.x + 18f * scale + b + gap, Screen.height * 0.45f, b, b), "LEFT", 12);
            TouchButton(new Rect(safe.x + 18f * scale + b + gap, Screen.height * 0.45f + b + gap, b, b), "RIGHT", 13);
            // Ten number keys are useful for cameras and keypads. In portrait the old
            // single row ran past the right edge and sat underneath E/GRAB/LIGHT, so
            // reverse-order hit testing sent those taps to the digit buttons. Use a
            // centered 5x2 grid at the top instead; landscape keeps the original row.
            if (Screen.width < Screen.height)
            {
                float ds = Mathf.Max(44f, 40f * scale);
                float dg = 6f * scale;
                float gridW = ds * 5f + dg * 4f;
                float gridX = Mathf.Clamp((Screen.width - gridW) * 0.5f,
                                          safe.x + 18f * scale,
                                          Mathf.Max(safe.x + 18f * scale, safe.x + safe.width - gridW - 18f * scale));
                // Keep the grid clear of the top inventory/title HUD and just above
                // the bottom action cluster; the tutorial banner occupies the middle.
                float gridY = bottom - 5f * b - 5f * gap;
                for (int i = 0; i < 10; i++)
                    TouchButton(new Rect(gridX + (i % 5) * (ds + dg), gridY + (i / 5) * (ds + dg), ds, ds), i.ToString(), 14 + i);
            }
            else
            {
                for (int i = 0; i < 10; i++)
                    TouchButton(new Rect(Screen.width * 0.32f + i * (44f * scale), bottom - b - 12f * scale, 40f * scale, 40f * scale), i.ToString(), 14 + i);
            }
        }

        // The generator panel uses the real IMGUI buttons; only OK/BACK are needed over it.
        void DrawUiButtons(Rect safe, float bottom)
        {
            float b = 62f * scale, gap = 10f * scale;
            float top = Screen.height - safe.y - safe.height;
            TouchButton(new Rect(safe.x + 18f * scale, top + 18f * scale, b, b), "OK", 8);
            TouchButton(new Rect(safe.x + 18f * scale + b + gap, top + 18f * scale, b, b), "BACK", 9);
        }

        float topOfSafe(Rect safe, float bottom) { return Screen.height - safe.y - safe.height; }

        void TouchButton(Rect r, string label, int action)
        {
            int idx = buttonCount++;
            buttonRects[idx] = r;
            buttonActions[idx] = action;
            int fontSize = Mathf.RoundToInt(13f * scale);
            if (touchStyle == null || touchStyle.fontSize != fontSize)
                touchStyle = new GUIStyle(GUI.skin.button) { fontSize = fontSize };
            bool down = action < actionHeld.Length && actionHeld[action] > 0;
            var old = GUI.backgroundColor;
            if (down) GUI.backgroundColor = new Color(1f, 0.78f, 0.18f);
            GUI.Box(r, label, touchStyle);
            GUI.backgroundColor = old;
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
