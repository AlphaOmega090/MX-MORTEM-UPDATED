// MX Mortem - first-person player: move, sprint, sneak/crawl, flashlight, magnet hands, laser, lockers, mask
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace MXMortem
{
    // one place for input, so it works with either Unity input system
    public enum K { W, A, S, D, Shift, Ctrl, E, F, M, Q, R, Tab, Esc, Enter, Space, U, P, N1, N2, N3, N4, N5, N6, N7, N8, N9, N0, Back, C, L, O, Up, Down, Left, Right, H }

    public static class Inp
    {
        // the automated play-through can "press" a key: held while set, and tapped every few frames
        public static bool autoE, autoClick, autoCtrl, autoRClick;
        static bool FakeHeld(K k) { return autoE && k == K.E || autoCtrl && k == K.Ctrl; }
        static bool FakeDown(K k) { return autoE && k == K.E && Time.frameCount % 8 == 0; }
        static bool FakeClick(int b) { if (b == 1 && autoRClick) return Time.frameCount % 5 == 0; return autoClick && b == 0 && Time.frameCount % 5 == 0; }
#if ENABLE_INPUT_SYSTEM
        static KeyControl Ctl(K k)
        {
            var kb = Keyboard.current;
            if (kb == null) return null;
            switch (k)
            {
                case K.W: return kb.wKey; case K.A: return kb.aKey; case K.S: return kb.sKey; case K.D: return kb.dKey;
                case K.Shift: return kb.leftShiftKey; case K.Ctrl: return kb.leftCtrlKey; case K.E: return kb.eKey;
                case K.F: return kb.fKey; case K.M: return kb.mKey; case K.Q: return kb.qKey; case K.R: return kb.rKey;
                case K.Tab: return kb.tabKey; case K.Esc: return kb.escapeKey; case K.Enter: return kb.enterKey;
                case K.Space: return kb.spaceKey; case K.U: return kb.uKey; case K.P: return kb.pKey; case K.C: return kb.cKey;
                case K.L: return kb.lKey; case K.O: return kb.oKey; case K.H: return kb.hKey;
                case K.N1: return kb.digit1Key; case K.N2: return kb.digit2Key; case K.N3: return kb.digit3Key; case K.N4: return kb.digit4Key;
                case K.N5: return kb.digit5Key; case K.N6: return kb.digit6Key; case K.N7: return kb.digit7Key; case K.N8: return kb.digit8Key;
                case K.N9: return kb.digit9Key; case K.N0: return kb.digit0Key; case K.Back: return kb.backspaceKey;
                case K.Up: return kb.upArrowKey; case K.Down: return kb.downArrowKey; case K.Left: return kb.leftArrowKey; case K.Right: return kb.rightArrowKey;
            }
            return null;
        }
        public static bool Held(K k) { var c = Ctl(k); return FakeHeld(k) || c != null && c.isPressed || (k == K.Shift && Keyboard.current != null && Keyboard.current.rightShiftKey.isPressed); }
        public static bool Down(K k) { var c = Ctl(k); return FakeDown(k) || c != null && c.wasPressedThisFrame; }
        public static Vector2 MouseDelta() { return Mouse.current == null ? Vector2.zero : Mouse.current.delta.ReadValue() * 0.08f; }
        public static bool MouseDown(int b) { if (FakeClick(b)) return true; if (Mouse.current == null) return false; return b == 0 ? Mouse.current.leftButton.wasPressedThisFrame : Mouse.current.rightButton.wasPressedThisFrame; }
#else
        static KeyCode Code(K k)
        {
            switch (k)
            {
                case K.W: return KeyCode.W; case K.A: return KeyCode.A; case K.S: return KeyCode.S; case K.D: return KeyCode.D;
                case K.Shift: return KeyCode.LeftShift; case K.Ctrl: return KeyCode.LeftControl; case K.E: return KeyCode.E;
                case K.F: return KeyCode.F; case K.M: return KeyCode.M; case K.Q: return KeyCode.Q; case K.R: return KeyCode.R;
                case K.Tab: return KeyCode.Tab; case K.Esc: return KeyCode.Escape; case K.Enter: return KeyCode.Return;
                case K.Space: return KeyCode.Space; case K.U: return KeyCode.U; case K.P: return KeyCode.P; case K.C: return KeyCode.C;
                case K.L: return KeyCode.L; case K.O: return KeyCode.O; case K.H: return KeyCode.H;
                case K.N1: return KeyCode.Alpha1; case K.N2: return KeyCode.Alpha2; case K.N3: return KeyCode.Alpha3; case K.N4: return KeyCode.Alpha4;
                case K.N5: return KeyCode.Alpha5; case K.N6: return KeyCode.Alpha6; case K.N7: return KeyCode.Alpha7; case K.N8: return KeyCode.Alpha8;
                case K.N9: return KeyCode.Alpha9; case K.N0: return KeyCode.Alpha0; case K.Back: return KeyCode.Backspace;
                case K.Up: return KeyCode.UpArrow; case K.Down: return KeyCode.DownArrow; case K.Left: return KeyCode.LeftArrow; case K.Right: return KeyCode.RightArrow;
            }
            return KeyCode.None;
        }
        public static bool Held(K k) { return FakeHeld(k) || Input.GetKey(Code(k)) || (k == K.Shift && Input.GetKey(KeyCode.RightShift)); }
        public static bool Down(K k) { return FakeDown(k) || Input.GetKeyDown(Code(k)); }
        public static Vector2 MouseDelta() { return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 2f; }
        public static bool MouseDown(int b) { return FakeClick(b) || Input.GetMouseButtonDown(b); }
#endif
    }

    public class Player : MonoBehaviour
    {
        public CharacterController cc;
        public Camera cam;
        public Light flash, spill;
        public float maskTime = MASK_MAX; public const float MASK_MAX = 30f;   // seconds of mask wear (air filter)
        public float stamina = 100f, battery = 100f, handsCharge, handsMax = 12f, laserCd, fear;
        public bool flashOn = true, hidden, maskOn, sprinting, sneaking, exhausted, magnet;
        public Locker locker;
        public float sensitivity = 1f;
        public bool invertY;
        public float fov = 72f;
        public bool noLaser;
        public bool lockMove;  // look around but don't walk (riding a lift, being pulled by the magnet)   // true while you're aiming at a button you can click
        float yaw, pitch, bobT, stepT, camH = 1.6f, slideT, bobAmt;
        Vector3 vel;
        // jumping: coyote time + jump buffer so it feels responsive, landing dip + noise
        float coyoteT, jumpBufT, landDip, airT, landNoiseT;
        bool wasGrounded = true;
        public bool airborne;
        public bool hasLaserTool = true, hasGrapple = true, hasMagnet = true, grappling;   // tools (found at the start of Part 1)
        Vector3 gAnchor, sv; float gT, gL, gMaxL;
        Vector3 gLand; bool gHasLand;
        bool gGliding; float gGlideStall;
        // a vent hook is a pull into a crawl vent: no swinging, a straight glide through the mouth
        Vector3 gMouth; bool gVentZip, gVentThru; float gVentStallT;
        public float magnetStr = 100f; public bool magnetTired;
        public static int floorSaves;
        public float RopeLen { get { return gL; } }
        public float RopeMax { get { return gMaxL; } }
        public const float GRAPPLE_RANGE = 24f;
        public Vector3 fling;          // momentum you keep after letting go of a rope
        public float grappleCd;
        LineRenderer rope;
        Transform hands, handL, handR;
        // cutscenes borrow the camera: hide the hands and the flashlight beam while they run
        public Transform Hands { get { return hands; } }

        public void ViewModel(bool on)
        {
            if (hands != null) hands.gameObject.SetActive(on && hasMagnet);
            if (flash != null) flash.enabled = on && flashOn;
            if (spill != null) spill.enabled = on && flashOn;
        }
        LineRenderer laser;
        float laserVis;
        Vector3 shakeOff;
        Vector3 handsHomePos, handLHomePos, handRHomePos;
        Quaternion handsHomeRot, handLHomeRot, handRHomeRot;
        int emote = -1;
        float emoteT;

        public static Player Create(Transform parent)
        {
            var go = new GameObject("Player");
            go.transform.SetParent(parent, false);
            go.layer = 2;
            var p = go.AddComponent<Player>();
            p.cc = go.AddComponent<CharacterController>();
            p.cc.height = 1.75f;
            p.cc.radius = 0.32f;
            p.cc.center = new Vector3(0, 0.875f, 0);
            p.cc.stepOffset = 0.35f;
            p.cc.slopeLimit = 50f;

            var camGo = new GameObject("PlayerCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(go.transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.6f, 0);
            p.cam = camGo.AddComponent<Camera>();
            p.cam.nearClipPlane = 0.05f;
            p.cam.farClipPlane = 120f;
            p.cam.fieldOfView = 72f;
            p.cam.clearFlags = CameraClearFlags.SolidColor;
            p.cam.backgroundColor = Color.black;
            camGo.AddComponent<AudioListener>();
            Game.EnablePost(p.cam);

            var fl = new GameObject("Flashlight");
            fl.transform.SetParent(camGo.transform, false);
            fl.transform.localPosition = new Vector3(0.12f, -0.1f, 0.15f);   // close to the eyes, so the beam lands where you look
            p.flash = fl.AddComponent<Light>();
            p.flash.type = LightType.Spot;
            p.flash.range = 40f;
            p.flash.spotAngle = 72f;
            p.flash.innerSpotAngle = 38f;
            p.flash.intensity = 13f;
            p.flash.color = new Color(1f, 0.96f, 0.88f);
            p.flash.shadows = LightShadows.Soft;
            // a soft glow around you from the flashlight's spill, so the room right next to you isn't pitch black
            p.spill = new GameObject("FlashSpill").AddComponent<Light>();
            p.spill.transform.SetParent(camGo.transform, false);
            p.spill.transform.localPosition = new Vector3(0f, 0f, 0.6f);
            p.spill.type = LightType.Point;
            p.spill.range = 7f;
            p.spill.intensity = 0.9f;
            p.spill.color = new Color(1f, 0.95f, 0.85f);
            p.spill.shadows = LightShadows.None;

            // the GrabPack-style magnet hands, visible at the bottom of the screen
            p.hands = new GameObject("Hands").transform;
            p.hands.SetParent(camGo.transform, false);
            p.hands.localPosition = new Vector3(0, -0.38f, 0.55f);
            var handM = MX.Mat(new Color(0.2f, 0.45f, 0.95f), 0.5f);
            p.handL = MX.Prim(PrimitiveType.Cube, p.hands, new Vector3(-0.32f, 0, 0), new Vector3(0.14f, 0.1f, 0.22f), handM).transform;
            p.handR = MX.Prim(PrimitiveType.Cube, p.hands, new Vector3(0.32f, 0, 0), new Vector3(0.14f, 0.1f, 0.22f), handM).transform;
            p.handsHomePos = p.hands.localPosition; p.handsHomeRot = p.hands.localRotation;
            p.handLHomePos = p.handL.localPosition; p.handRHomePos = p.handR.localPosition;
            p.handLHomeRot = p.handL.localRotation; p.handRHomeRot = p.handR.localRotation;
            MX.SetLayer(p.hands.gameObject, 2);

            p.laser = camGo.AddComponent<LineRenderer>();
            p.laser.positionCount = 2;
            p.laser.startWidth = 0.04f;
            p.laser.endWidth = 0.02f;
            p.laser.material = MX.Mat(new Color(1f, 0.15f, 0.1f), 0f, 4f);
            p.laser.enabled = false;
            return p;
        }

        public Vector3 HeadPos() { return transform.position + Vector3.up * (sneaking ? 0.9f : 1.6f); }
        public bool FlashOn() { return flashOn && !hidden; }   // the flashlight never runs out

        public bool LightsUp(Vector3 p, float range)
        {
            if (!FlashOn()) return false;
            Vector3 d = p - cam.transform.position;
            return d.magnitude < range && Vector3.Angle(cam.transform.forward, d) < 22f;
        }

        public void Teleport(Vector3 p)
        {
            cc.enabled = false;
            transform.position = p;
            cc.enabled = true;
            vel = Vector3.zero;
        }

        // turn the view toward a point, a little each frame (k = 0..1 of the way there)
        public void LookToward(Vector3 target, float k)
        {
            Vector3 d = target - cam.transform.position;
            if (d.sqrMagnitude < 0.0001f) return;
            float wy = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float wp = -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
            yaw = Mathf.LerpAngle(yaw, wy, k);
            pitch = Mathf.Lerp(pitch, Mathf.Clamp(wp, -80f, 80f), k);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
        }

        public void Face(Vector3 dir)
        {
            dir.y = 0;
            if (dir.sqrMagnitude > 0.01f) yaw = Quaternion.LookRotation(dir).eulerAngles.y;
            pitch = 0;
        }

        public void PlayEmote(int gesture)
        {
            if (gesture < 0 || gesture > 2) return;
            emote = gesture;
            emoteT = 0.9f;
        }

        void TickEmote(float dt)
        {
            if (hands == null || handL == null || handR == null) return;
            float weight = emoteT > 0f ? Mathf.Sin((1f - emoteT / 0.9f) * Mathf.PI) : 0f;
            emoteT = Mathf.Max(0f, emoteT - dt);

            hands.localPosition = handsHomePos + (emote == 0 ? Vector3.down * 0.1f : Vector3.zero) * weight;
            hands.localRotation = Quaternion.Slerp(handsHomeRot, Quaternion.Euler(emote == 0 ? 9f : 0f, 0f, 0f), weight);
            handL.localPosition = handLHomePos;
            handR.localPosition = handRHomePos;
            handL.localRotation = handLHomeRot;
            handR.localRotation = handRHomeRot;
            if (emote == 1)
            {
                handR.localPosition += Vector3.up * (0.28f * weight);
                handR.localRotation = Quaternion.Euler(0f, 0f, -35f * weight);
            }
            else if (emote == 2)
            {
                handL.localPosition += new Vector3(0.18f, 0.1f, 0.08f) * weight;
                handR.localPosition += new Vector3(-0.18f, 0.1f, 0.08f) * weight;
                handL.localRotation = Quaternion.Euler(10f * weight, 0f, -24f * weight);
                handR.localRotation = Quaternion.Euler(10f * weight, 0f, 24f * weight);
            }
            if (emoteT <= 0f) emote = -1;
        }

        public void Tick(float dt, bool control)
        {
            var g = Game.I;
            if (g == null) return;
            // look
            if (control)
            {
                var md = Inp.MouseDelta() * sensitivity;
                yaw += md.x;
                pitch = Mathf.Clamp(pitch - md.y * (invertY ? -1f : 1f), -80f, 80f);
                if (cam != null && Mathf.Abs(cam.fieldOfView - fov) > 0.01f) cam.fieldOfView = fov;
            }
            if (hidden && locker != null)
            {
                // peeking out of a locker through the slits
                cam.transform.position = locker.transform.position + Vector3.up * 1.65f + locker.transform.forward * 0.1f;
                yaw = Mathf.Clamp(Mathf.DeltaAngle(locker.transform.eulerAngles.y, yaw), -50f, 50f) + locker.transform.eulerAngles.y;
                cam.transform.rotation = Quaternion.Euler(Mathf.Clamp(pitch, -30f, 30f), yaw, 0);
                hands.gameObject.SetActive(false);
                flash.enabled = false; spill.enabled = false;
                battery = Mathf.Min(100f, battery);
                return;
            }
            hands.gameObject.SetActive(hasMagnet || emoteT > 0f);
            TickEmote(dt);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            grappleCd -= dt;
            if (grappling) { TickSwing(dt, control); return; }

            // move
            Vector2 mv = Vector2.zero;
            if (control && !lockMove)
            {
                if (Inp.Held(K.W) || Inp.Held(K.Up)) mv.y += 1;
                if (Inp.Held(K.S) || Inp.Held(K.Down)) mv.y -= 1;
                if (Inp.Held(K.D) || Inp.Held(K.Right)) mv.x += 1;
                if (Inp.Held(K.A) || Inp.Held(K.Left)) mv.x -= 1;
            }
            bool wantSneak = control && (Inp.Held(K.Ctrl) || Inp.Held(K.C));
            // running at a low opening (a vent): duck and slide in without having to press Ctrl
            if (control && !wantSneak && mv.y > 0.1f)
            {
                Vector3 fwd = transform.forward;
                bool headBlocked = Physics.Raycast(transform.position + Vector3.up * 1.6f, fwd, 1.6f, ~(1 << 2), QueryTriggerInteraction.Ignore);
                bool lowClear = !Physics.Raycast(transform.position + Vector3.up * 0.55f, fwd, 1.5f, ~(1 << 2), QueryTriggerInteraction.Ignore);
                if (headBlocked && lowClear) { wantSneak = true; if (sprinting && slideT <= 0f) slideT = 0.55f; }
            }
            // stay crouched while there's something just above your head (vents)
            if (!wantSneak && sneaking && Physics.SphereCast(transform.position + Vector3.up * 0.5f, 0.3f, Vector3.up, out RaycastHit _, 1.1f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                wantSneak = true;
            sneaking = wantSneak;
            cc.height = sneaking ? 1.0f : 1.75f;
            cc.center = new Vector3(0, cc.height * 0.5f, 0);
            bool moving = mv.sqrMagnitude > 0.01f;
            sprinting = control && moving && Inp.Held(K.Shift) && !sneaking && !exhausted && !maskOn;
            if (sprinting) { stamina -= 20f * dt; if (stamina <= 0f) { stamina = 0f; exhausted = true; } }
            else stamina = Mathf.Min(100f, stamina + (moving ? 10f : 18f) * dt);
            if (exhausted && stamina >= 40f) exhausted = false;
            // the mask's air filter runs out while you wear it, and slowly clears when it's off
            if (maskOn)
            {
                maskTime -= dt;
                if (maskTime <= 0f) { maskTime = 0f; maskOn = false; Game.I.Say("The mask's filter clogged - you had to pull it off. Wait for it to clear.", 3f); }
            }
            else maskTime = Mathf.Min(MASK_MAX, maskTime + dt * 0.6f);
            float speed = sneaking ? 1.9f : (sprinting ? 6f : 3.6f);
            if (slideT > 0f) { slideT -= dt; if (sneaking) speed = Mathf.Lerp(1.9f, 5.2f, slideT / 0.55f); }   // keep your momentum as you dive in
            if (exhausted) speed *= 0.75f;
            if (fear > 70f) speed *= 0.82f;
            Vector3 wish = (transform.forward * mv.y + transform.right * mv.x).normalized * speed;
            vel.x = wish.x + fling.x;
            vel.z = wish.z + fling.z;
            fling = Vector3.MoveTowards(fling, Vector3.zero, (cc.isGrounded ? 22f : 1.2f) * dt);   // swing momentum carries you through the air
            // jump (Space): costs stamina, can't jump while crouched/exhausted or wearing the mask
            bool grounded = cc.isGrounded;
            coyoteT = grounded ? 0.12f : coyoteT - dt;
            jumpBufT = (control && !lockMove && Inp.Down(K.Space)) ? 0.15f : jumpBufT - dt;
            if (jumpBufT > 0f && coyoteT > 0f && !sneaking && !exhausted && !maskOn && stamina >= 10f)
            {
                vel.y = 6.2f;              // ~1 m hop: clears low props, conveyor belts and rails
                stamina -= 10f;
                jumpBufT = 0f; coyoteT = 0f;
                grounded = false;
                Sfx.Play("whoosh", 0.12f, 1.6f);
            }
            if (grounded && vel.y <= 0f) vel.y = -7f;   // stick to the floor at a sprint so small bumps don't lift you off it
            else vel.y -= 18f * dt;
            var flags = cc.enabled ? cc.Move(vel * dt) : CollisionFlags.None;
            // safety net: never sink into the floor. If you somehow end up below a walkable floor tile, you're put back on top of it
            if (cc.enabled && transform.position.y < -0.04f && Level.I != null)
            {
                var ft = MX.Tile(transform.position);
                if (Level.I.Walkable(ft)) { Teleport(new Vector3(transform.position.x, 0.02f, transform.position.z)); vel.y = 0f; floorSaves++; }
            }
            if ((flags & CollisionFlags.Above) != 0 && vel.y > 0f) vel.y = 0f;   // bonk your head on the ceiling / vent roof
            grounded = cc.isGrounded;
            airborne = !grounded;
            if (!grounded) airT += dt;
            if (grounded && !wasGrounded && airT > 0.2f)
            {
                // landing: a thud the MXs (and security bots) can hear
                landDip = Mathf.Min(0.25f, airT * 0.3f);
                landNoiseT = 0.35f;
                Sfx.Play("step", 0.55f, 0.7f);
            }
            if (grounded) airT = 0f;
            wasGrounded = grounded;
            landDip = Mathf.MoveTowards(landDip, 0f, dt * 1.2f);
            landNoiseT -= dt;

            // noise for Aagar
            g.noiseRadius = !moving ? 0f : (sprinting ? 12f : (sneaking ? 0f : 4.5f));
            if (landNoiseT > 0f) g.noiseRadius = Mathf.Max(g.noiseRadius, 9f);

            // camera height, bob, shake
            camH = Mathf.Lerp(camH, sneaking ? 0.85f : 1.6f, dt * 10f);
            // head bob: a smooth sway that eases in and out (sprinting is a longer stride, not a faster jitter)
            bool bobbing = moving && (grounded || coyoteT > 0f);
            bobAmt = Mathf.Lerp(bobAmt, bobbing ? (sprinting ? 0.05f : 0.035f) : 0f, dt * 6f);
            if (bobbing) bobT += dt * (sprinting ? 9.5f : (sneaking ? 5f : 8f));
            float bob = Mathf.Sin(bobT) * bobAmt;
            // screen shake: smooth noise instead of a new random jolt every frame
            float tn = Time.time * 18f;
            shakeOff = g.shake > 0f ? new Vector3(Mathf.PerlinNoise(tn, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, tn) - 0.5f, 0f) * g.shake * 0.2f : Vector3.zero;
            cam.transform.localPosition = new Vector3(0, camH + bob - landDip, 0) + shakeOff;
            cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            if (moving && !airborne)
            {
                stepT -= dt * speed;
                if (stepT <= 0f)
                {
                    stepT = 2.4f;
                    if (!sneaking) Sfx.Play("step", sprinting ? 0.5f : 0.3f, Random.Range(0.9f, 1.1f));
                }
            }

            // flashlight
            if (control && Inp.Down(K.F)) { flashOn = !flashOn; Sfx.Play("buzz", 0.15f, 3f); }
            flash.enabled = FlashOn();
            spill.enabled = FlashOn();
            float flick = (fear > 70f && Random.value < 0.04f) ? 0.35f : 1f;
            flash.intensity = 13f * flick * (1f - Mathf.Clamp01(g.dread) * 0.35f);
            spill.intensity = 0.9f * flick;
            // always aim the beam at exactly what the crosshair is on, wherever the camera looks
            Vector3 aim = cam.transform.position + cam.transform.forward * 30f;
            if (Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit fh, 30f, ~(1 << 2), QueryTriggerInteraction.Ignore)) aim = fh.point;
            flash.transform.rotation = Quaternion.Slerp(flash.transform.rotation, Quaternion.LookRotation(aim - flash.transform.position), Mathf.Clamp01(dt * 25f));

            // magnet hands: hold E
            // the magnet hands have a strength limit: holding E drains it, letting go recharges it.
            // Run it dry and they overheat until they're back to a third.
            magnet = control && hasMagnet && Inp.Held(K.E) && !magnetTired;
            if (magnet) { magnetStr -= 22f * dt; if (magnetStr <= 0f) { magnetStr = 0f; magnetTired = true; Sfx.Play("buzz", 0.3f, 1.4f); } }
            else { magnetStr = Mathf.Min(100f, magnetStr + 28f * dt); if (magnetTired && magnetStr >= 35f) magnetTired = false; }
            handsCharge = Mathf.Max(0f, handsCharge - dt);
            float reach = magnet ? 0.75f : 0.55f;
            hands.localPosition = new Vector3(0, -0.38f + bob * 0.5f, reach);
            var hm = handsCharge > 0f ? MX.Mat(new Color(1f, 0.85f, 0.2f), 0.5f, 1.5f) : (magnet ? MX.Mat(new Color(0.3f, 0.6f, 1f), 0.5f, 1f) : MX.Mat(new Color(0.2f, 0.45f, 0.95f), 0.5f));
            handL.GetComponent<Renderer>().sharedMaterial = hm;
            handR.GetComponent<Renderer>().sharedMaterial = hm;

            // laser cutter: left click
            laserCd = Mathf.Max(0f, laserCd - dt);
            laserVis -= dt;
            laser.enabled = laserVis > 0f;
            if (control && !noLaser && hasLaserTool && Inp.MouseDown(0) && laserCd <= 0f)
            {
                if (battery < 10f) g.Say("Not enough battery for the laser.", 1.5f);
                else FireLaser();
            }
        }

        // ---------------------------------------------------------------- grappling hook (Poppy Playtime style: you hang on the rope and swing)
        public bool StartGrapple(Vector3 anchor, Vector3 land)
        {
            // never zip through a wall or a ceiling: the pull has to be clear with the player's own body, but only
            // up to just short of the hook itself - its pole and its mount are not walls in your way
            Vector3 from = transform.position + Vector3.up * 0.6f;
            Vector3 dir = anchor - from;
            if (dir.magnitude > 0.95f)
            {
                RaycastHit blocked;
                float len = Mathf.Max(0.05f, dir.magnitude - 0.9f);
                if (Physics.CapsuleCast(from + Vector3.up * 0.28f, from - Vector3.up * 0.28f, 0.18f, dir.normalized,
                                        out blocked, len, ~(1 << 2), QueryTriggerInteraction.Ignore))
                { Refuse(); return false; }
            }
            // and there has to be room to stand where you come down - crouched, since a vent mouth is only 1.45 m tall.
            // Start the test over the floor you land on, so the catwalk (or deck) under your feet is not "something in the way".
            Vector3 p0 = land + Vector3.up * 0.5f, p1 = land + Vector3.up * 1.15f;
            foreach (var h in Physics.OverlapCapsule(p0, p1, 0.22f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                if (h != null && !h.transform.IsChildOf(transform)) { Refuse(); return false; }
            gLand = land; gHasLand = true; gGliding = false; gGlideStall = 0f;
            if (rope == null)
            {
                var rg = new GameObject("grapple_rope");
                rg.transform.SetParent(transform, false);
                rope = rg.AddComponent<LineRenderer>();
                rope.positionCount = 2; rope.startWidth = 0.035f; rope.endWidth = 0.025f;
                rope.material = MX.Mat(new Color(0.15f, 0.15f, 0.17f), 0.3f);
                rope.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            gAnchor = anchor; gT = 0f;
            Vector3 c = transform.position + Vector3.up;
            gL = Vector3.Distance(c, anchor);
            gMaxL = Mathf.Clamp(anchor.y - 2f, 1.5f, 14f);     // the lowest point of the swing keeps your feet off the floor (and out of the sludge)
            sv = new Vector3(vel.x, Mathf.Max(vel.y, 0f), vel.z);
            grappling = true; airborne = true; sneaking = false;
            cc.height = 1.75f; cc.center = new Vector3(0, 0.875f, 0);
            // if you are being pulled into a crawl vent, go in crouched or you will not fit through the mouth
            var lt = MX.Tile(land);
            var gi2 = Game.I;
            float lceil = MX.WALL_H; bool lvent = false;
            if (gi2 != null && gi2.level != null) { lceil = gi2.level.Ceil(lt); lvent = gi2.level.IsVent(lt); }
            if (lvent || lceil < 1.85f) { sneaking = true; cc.height = 1.0f; cc.center = new Vector3(0, 0.5f, 0); }
            // a vent mouth is only as wide as its opening: a diagonal line at the tile centre catches the frame's corner,
            // so line up square in front of the mouth first and go straight in
            gVentZip = lvent; gVentThru = false; gVentStallT = 0f;
            if (lvent && gi2 != null && gi2.level != null)
            {
                var lvl0 = gi2.level;
                var room = lt; float bd = float.MaxValue;
                var here = MX.Tile(transform.position);
                foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    var n = lt + d;
                    if (!lvl0.InB(n) || lvl0.IsVent(n) || lvl0.IsWall(n)) continue;
                    float dd = (n - here).sqrMagnitude;
                    if (dd < bd) { bd = dd; room = n; }
                }
                Vector3 a0 = MX.W(lt, 0f), b0 = MX.W(room, 0f);
                gMouth = Vector3.Lerp(a0, b0, 0.65f);   // just past the frame, on the vent side of the opening
                gMouth.y = land.y;
            }
            Sfx.Play("whoosh", 0.9f, 1.3f); Sfx.Play("zap", 0.25f, 2f);
            return true;
        }

        void Refuse()
        {
            if (Game.I != null) Game.I.Say("Can't reach - something's in the way.", 2f);
            Sfx.Play("buzz", 0.4f);
        }

        // the end of a zip: stop on the land point, head under the ceiling, crouched in a vent
        void Settle()
        {
            grappling = false; grappleCd = 0.25f;
            if (rope != null) rope.enabled = false;
            vel = Vector3.zero; sv = Vector3.zero; fling = Vector3.zero; gHasLand = false;
            gVentZip = false; gVentThru = false; gVentStallT = 0f; gGliding = false;
            var t = MX.Tile(transform.position);
            float ceil = MX.WALL_H; bool vent = false;
            var gi = Game.I;
            if (gi != null && gi.level != null) { ceil = gi.level.Ceil(t); vent = gi.level.IsVent(t); }
            if (vent) { sneaking = true; cc.height = 1.0f; cc.center = new Vector3(0, 0.5f, 0); }
            float room = ceil - cc.height - 0.03f;
            if (transform.position.y > room)
            {
                var p = transform.position;
                p.y = Mathf.Max(0f, room);
                transform.position = p;
            }
            camH = sneaking ? 0.85f : 1.6f;
            airborne = false;
            Sfx.Play("step", 0.35f);
        }

        // reeled onto the landing point with the controller: over the lip of a catwalk, through a doorway, onto the tile
        void GlideToLand(float dt, bool control)
        {
            float d0 = (gLand - transform.position).magnitude;
            Vector3 to = gLand - transform.position; to.y = 0f;
            float dy = (gLand.y + 0.02f) - transform.position.y;
            Vector3 step = to.normalized * Mathf.Min(to.magnitude, 7f * dt);
            step.y = Mathf.Clamp(dy, -7f * dt, 7f * dt);
            cc.Move(step);
            float d1 = (gLand - transform.position).magnitude;
            if (d1 < d0 - 0.002f) gGlideStall = 0f; else gGlideStall += dt;   // rake against the deck face while you climb over it
            cam.transform.localPosition = new Vector3(0, 1.6f, 0);
            cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            if (rope != null)
            {
                rope.enabled = true;
                rope.SetPosition(0, hands.position + transform.right * 0.15f);
                rope.SetPosition(1, gAnchor);
            }
            if (d1 < 0.55f || gGlideStall > 0.8f) { Settle(); return; }
            if (control && (Inp.Down(K.Space) || (Inp.MouseDown(1) && gT > 0.2f))) { LetGo(Inp.Down(K.Space)); return; }
        }

        // pulled into a crawl vent: glide on the crouched body to the mouth, then on to the land tile inside
        void VentZip(float dt)
        {
            gT += dt;
            Vector3 pos = transform.position;
            Vector3 target = gVentThru ? gLand : gMouth;
            Vector3 to = target - pos; to.y = 0f;
            float d = to.magnitude;
            if (gVentThru && d < 0.12f)
            {
                var p = gLand; p.y = gLand.y + 0.02f;
                transform.position = p;
                Settle();
                return;
            }
            if (!gVentThru && d < 0.10f) { gVentThru = true; gVentStallT = 0f; }
            else
            {
                Vector3 step = to.normalized * Mathf.Min(d, 9f * dt);
                step.y = Mathf.Clamp((gLand.y + 0.02f) - pos.y, -8f * dt, 8f * dt);
                cc.Move(step);
                float moved = MX.Flat(transform.position, pos);
                // the mouth frame eats a little of every step: only give up when you truly stop making progress
                if (moved < step.magnitude * 0.3f) gVentStallT += dt; else gVentStallT = 0f;
                if (gVentStallT > 0.7f) { Settle(); return; }
            }
            cam.transform.localPosition = new Vector3(0, 1.6f, 0);
            cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            if (rope != null)
            {
                rope.enabled = true;
                rope.SetPosition(0, hands.position + transform.right * 0.15f);
                rope.SetPosition(1, gAnchor);
            }
            if (Mathf.Repeat(gT, 0.6f) < dt) Sfx.Play("whoosh", 0.3f, 0.9f);
        }

        void LetGo(bool jump)
        {
            grappling = false; grappleCd = 0.35f;
            if (rope != null) rope.enabled = false;
            vel.y = sv.y + (jump ? 2.5f : 0f);
            fling = new Vector3(sv.x, 0f, sv.z);
            Sfx.Play("whoosh", 0.5f, 1.6f);
        }

        void TickSwing(float dt, bool control)
        {
            if (gVentZip) { VentZip(dt); return; }
            gT += dt;
            // the swing has had its moment: from here the hook reels you onto its landing point
            if (gHasLand)
            {
                Vector3 tol = gLand - transform.position; tol.y = 0f;
                if (!gGliding && (tol.magnitude < 3.2f || (gT > 0.55f && tol.magnitude < 9f)))
                { gGliding = true; gGlideStall = 0f; }
                if (gGliding) { GlideToLand(dt, control); return; }
            }
            Vector2 mv = Vector2.zero;
            if (control)
            {
                if (Inp.Held(K.W) || Inp.Held(K.Up)) mv.y += 1;
                if (Inp.Held(K.S) || Inp.Held(K.Down)) mv.y -= 1;
                if (Inp.Held(K.D) || Inp.Held(K.Right)) mv.x += 1;
                if (Inp.Held(K.A) || Inp.Held(K.Left)) mv.x -= 1;
            }
            Vector3 f = cam.transform.forward; f.y = 0; f.Normalize();
            Vector3 r = cam.transform.right; r.y = 0; r.Normalize();
            Vector3 c = transform.position + Vector3.up;
            sv.y -= 18f * dt;                                                   // gravity pulls you down the arc...
            sv += (f * mv.y + r * mv.x) * 8.5f * dt;                            // ...and you pump with WASD to swing higher
            sv *= 1f - 0.1f * dt;
            if (control && Inp.Held(K.Shift)) gL = Mathf.Max(1.5f, gL - 4.5f * dt);                    // climb the rope
            if (control && (Inp.Held(K.Ctrl) || Inp.Held(K.C))) gL = Mathf.Min(gMaxL, gL + 4.5f * dt);  // let rope out
            if (gL > gMaxL) gL = Mathf.MoveTowards(gL, gMaxL, 9f * dt);        // grabbed from far away: the rope reels you in
            Vector3 nc = c + sv * dt, d = nc - gAnchor;
            if (d.magnitude > gL)
            {
                Vector3 n = d.normalized;
                nc = gAnchor + n * gL;
                float outward = Vector3.Dot(sv, n);
                if (outward > 0f) sv -= n * outward;                            // the rope goes taut: only the swing is left
            }
            var fl = cc.enabled ? cc.Move(nc - c) : CollisionFlags.None;
            if ((fl & CollisionFlags.Sides) != 0) sv *= 0.6f;
            if ((fl & CollisionFlags.Above) != 0 && sv.y > 0f) sv.y = 0f;
            cam.transform.localPosition = new Vector3(0, 1.6f, 0);
            cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            rope.enabled = true;
            rope.SetPosition(0, hands.position + transform.right * 0.15f);
            rope.SetPosition(1, gAnchor);
            if (Mathf.Repeat(gT, 0.6f) < dt && sv.magnitude > 4f) Sfx.Play("whoosh", Mathf.Clamp01(sv.magnitude / 14f) * 0.4f, 0.8f);
            if (control && (Inp.Down(K.Space) || (Inp.MouseDown(1) && gT > 0.2f))) { LetGo(Inp.Down(K.Space)); return; }
            // landed on something - but if a landing point is in reach, hold on: the glide takes you there first
            float letGoT = gHasLand && MX.Flat(gLand, transform.position) < 9f ? 0.55f : 0.35f;
            if (cc.isGrounded && gT > letGoT && sv.y <= 0.5f) LetGo(false);
        }

        // snap the view onto a world point: the kill cam starts looking the MX in the face
        public void SnapLook(Vector3 world)
        {
            Vector3 d = world - (transform.position + Vector3.up * camH);
            if (d.sqrMagnitude < 0.0001f) return;
            float flat = new Vector2(d.x, d.z).magnitude;
            yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            pitch = -Mathf.Atan2(d.y, Mathf.Max(0.0001f, flat)) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (cam != null) cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
        }

        public void FireLaser()
        {
            var g = Game.I;
            laserCd = 4f;
            battery = Mathf.Max(0f, battery - 15f);
            Vector3 o = cam.transform.position;
            Vector3 d = cam.transform.forward;
            float len = 25f;
            RaycastHit hit;
            if (Physics.Raycast(o, d, out hit, 25f, ~(1 << 2), QueryTriggerInteraction.Ignore)) len = hit.distance;
            laser.SetPosition(0, o + cam.transform.right * 0.3f - cam.transform.up * 0.25f);
            laser.SetPosition(1, o + d * len);
            laserVis = 0.25f;
            Sfx.Play("zap", 0.8f);
            foreach (var e in g.enemies)
            {
                if (e == null) continue;
                Vector3 rel = e.transform.position + Vector3.up * 1.2f - o;
                float along = Vector3.Dot(rel, d);
                if (along > 0f && along < len + 0.5f && Vector3.Cross(d, rel).magnitude < 1.0f)
                {
                    e.stun = (e.kind == "omega" && g.chaseMode) ? 1.5f : 4f;
                    if (e.kind == "sudden") { e.flee = 2f; e.stare = 0f; }
                }
            }
        }
    }
}
