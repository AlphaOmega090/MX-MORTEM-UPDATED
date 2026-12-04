// MX Mortem - gamepad focus/navigation for the existing IMGUI screens (new file).
// Every menu button keeps calling the same GUI.Button path for mouse/touch; when a
// gamepad is connected the wrapper also gives that button a visible focus ring and
// lets D-pad + A activate it. With no gamepad it is a transparent pass-through, so
// desktop mouse and keyboard behave exactly as before.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public static class PlatformUI
    {
        struct Control
        {
            public Rect rect;
            public bool slider;
            public float min, max;
        }

        static readonly List<Control> current = new List<Control>(48);
        static readonly List<Control> previous = new List<Control>(48);
        static int focus = -1;
        static bool confirmUsed;
        static bool sliderUsed;
        static int sliderDir;
        static bool sliderEditing;

        public static bool MenuActive { get { return PlatformInput.GamepadActive && previous.Count > 0; } }
        public static int FocusIndex { get { return focus; } }

        // Called once from PlatformInput.Tick, before any OnGUI in the frame. Navigation
        // uses the controls registered by the previous OnGUI pass; the new pass fills
        // current with its layout.
        public static void Tick()
        {
            previous.Clear();
            previous.AddRange(current);
            current.Clear();
            confirmUsed = false;
            sliderUsed = false;
            sliderDir = 0;

            if (!PlatformInput.GamepadActive)
            {
                focus = -1;
                sliderEditing = false;
                return;
            }
            if (previous.Count == 0)
            {
                focus = -1;
                sliderEditing = false;
                return;
            }
            if (focus < 0 || focus >= previous.Count)
            {
                focus = 0;
                sliderEditing = false;
            }

            int dx = (PlatformInput.MenuRight ? 1 : 0) - (PlatformInput.MenuLeft ? 1 : 0);
            // IMGUI y grows downward: D-pad down must search increasing y, not decreasing.
            int dy = (PlatformInput.MenuDown ? 1 : 0) - (PlatformInput.MenuUp ? 1 : 0);

            // A slider is navigated like any other control. A enters value-edit mode;
            // only then do left/right change the value. This keeps every column reachable.
            if (sliderEditing)
            {
                if (!previous[focus].slider) sliderEditing = false;
                else if (PlatformInput.MenuConfirm)
                {
                    // A second A leaves edit mode without activating another control.
                    sliderEditing = false;
                    confirmUsed = true;
                    return;
                }
                else if (dx != 0)
                {
                    sliderDir = dx;
                    return;
                }
                else if (dy == 0) return;
                else sliderEditing = false;
            }
            else if (PlatformInput.MenuConfirm && previous[focus].slider)
            {
                sliderEditing = true;
                confirmUsed = true;
                return;
            }

            if (dx == 0 && dy == 0) return;
            int next = Find(previous[focus].rect.center, dx, dy);
            if (next >= 0)
            {
                focus = next;
                sliderEditing = false;
            }
        }

        static int Find(Vector2 from, int dx, int dy)
        {
            int best = -1;
            float bestScore = float.MaxValue;
            for (int i = 0; i < previous.Count; i++)
            {
                if (i == focus) continue;
                Vector2 d = previous[i].rect.center - from;
                float along = d.x * dx + d.y * dy;
                if (along <= 1f) continue;                       // not in the pressed direction
                float across = Mathf.Abs(d.x * dy - d.y * dx);
                // Prefer the nearest control in the direction; strongly prefer the same row/column.
                float score = along + across * 2.25f;
                if (score < bestScore) { bestScore = score; best = i; }
            }
            return best;
        }

        static int Register(Rect r, bool slider = false, float min = 0f, float max = 1f)
        {
            for (int i = 0; i < current.Count; i++)
            {
                var c = current[i];
                if (c.slider == slider && Mathf.Abs(c.rect.x - r.x) < 0.5f && Mathf.Abs(c.rect.y - r.y) < 0.5f &&
                    Mathf.Abs(c.rect.width - r.width) < 0.5f && Mathf.Abs(c.rect.height - r.height) < 0.5f)
                    return i;
            }
            current.Add(new Control { rect = r, slider = slider, min = min, max = max });
            return current.Count - 1;
        }

        static bool Focused(int index) { return PlatformInput.GamepadActive && index == focus; }

        // The title uses custom-drawn rows and needs to know whether the gamepad is on
        // the invisible click target before the target itself is drawn.
        public static bool IsFocused(Rect r)
        {
            if (!PlatformInput.GamepadActive || focus < 0 || focus >= previous.Count) return false;
            var c = previous[focus].rect;
            return Mathf.Abs(c.x - r.x) < 1f && Mathf.Abs(c.y - r.y) < 1f &&
                   Mathf.Abs(c.width - r.width) < 1f && Mathf.Abs(c.height - r.height) < 1f;
        }

        static void DrawFocus(Rect r, bool editing = false)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            Color old = GUI.color;
            GUI.color = editing ? new Color(0.35f, 0.95f, 1f, 0.95f) : new Color(1f, 0.78f, 0.18f, 0.95f);
            const float t = 2f, o = 4f;
            GUI.DrawTexture(new Rect(r.x - o, r.y - o, r.width + o * 2f, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x - o, r.yMax + o - t, r.width + o * 2f, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x - o, r.y - o, t, r.height + o * 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.xMax + o - t, r.y - o, t, r.height + o * 2f), Texture2D.whiteTexture);
            GUI.color = old;
        }

        static bool ActivateNow()
        {
            return PlatformInput.GamepadActive && PlatformInput.MenuConfirm && !confirmUsed &&
                   Event.current != null && Event.current.type == EventType.Repaint;
        }

        public static bool Button(Rect r, string text, GUIStyle style = null)
        {
            return Button(r, new GUIContent(text), style);
        }

        public static bool Button(Rect r, GUIContent content, GUIStyle style)
        {
            // No gamepad: exactly the old call, no registration, no focus, no added input.
            if (!PlatformInput.GamepadActive)
                return style == null ? GUI.Button(r, content) : GUI.Button(r, content, style);

            int index = Register(r);
            bool mouse = style == null ? GUI.Button(r, content) : GUI.Button(r, content, style);
            if (mouse && Event.current != null && Event.current.type == EventType.MouseDown) { focus = index; sliderEditing = false; }

            bool pad = false;
            if (Focused(index) && ActivateNow())
            {
                confirmUsed = true;
                pad = true;
            }
            if (Focused(index)) DrawFocus(r, false);
            return mouse || pad;
        }

        // The value step is kept separate from IMGUI so the gamepad edit path can be
        // tested without an OnGUI context. A D-pad nudge is 5% of the slider range.
        public static float StepSlider(float value, float min, float max, int dir)
        {
            return Mathf.Clamp(value + dir * Mathf.Max(0.01f, (max - min) * 0.05f), min, max);
        }

        public static float Slider(Rect r, float value, float min, float max)
        {
            if (!PlatformInput.GamepadActive) return GUI.HorizontalSlider(r, value, min, max);

            int index = Register(r, true, min, max);
            float mouse = GUI.HorizontalSlider(r, value, min, max);
            if (Mathf.Abs(mouse - value) > 0.00001f && Event.current != null && Event.current.type == EventType.MouseDown)
            {
                focus = index;
                sliderEditing = false;
            }

            float result = mouse;
            if (Focused(index) && sliderDir != 0 && !sliderUsed)
            {
                sliderUsed = true;
                result = StepSlider(value, min, max, sliderDir);
            }
            if (Focused(index)) DrawFocus(r, sliderEditing);
            return result;
        }
    }
}
