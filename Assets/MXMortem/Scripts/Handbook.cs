// MX Mortem - the Employee Handbook: a little picture book with the controls and how each tool works,
// with real screenshots from the factory and small animated diagrams (the swing, the generator crank...).
// H opens it any time; it opens by itself the first time you pick up the grappling hook.
using UnityEngine;

namespace MXMortem
{
    public partial class Game
    {
        int bookPage;
        bool bookAutoShown;
        class BookPage { public string title, img; public string[] keys; public string body; public string anim; }
        static readonly BookPage[] BOOK = {
            new BookPage { title = "MOVING AROUND", img = "guide_move", anim = "",
                keys = new[] { "W A S D|walk", "SHIFT|sprint (uses stamina)", "CTRL|sneak - MXs hear you less", "SPACE|jump", "F|flashlight" },
                body = "Life Co. is big and dark. Sneak past sleeping MXs, sprint only when you have to - running is loud." },
            new BookPage { title = "MAGNETIC HAND", img = "guide_magnet", anim = "magnet",
                keys = new[] { "1|fit the magnetic hand", "HOLD E|pull items toward you", "HOLD E + look|drag heavy crates and carts", "TAP E|charge at a socket, then power a panel" },
                body = "The blue hands grab anything metal. Look at a key card, a fuse or a tape and HOLD E - it flies to you. Charge them at a blue socket and carry the power to a dead panel." },
            new BookPage { title = "LASER CUTTER", img = "guide_laser", anim = "",
                keys = new[] { "3|fit the laser cutter", "LEFT CLICK|fire the laser", "", "4 shots per battery, 3 s between shots", "Charge at a socket or pick up a battery" },
                body = "A short burst stuns an MX for a few seconds. It won't stop them for good - use the time to run or hide." },
            new BookPage { title = "GRAPPLING HOOK", img = "guide_grapple", anim = "swing",
                keys = new[] { "2|fit the grappling hook", "RIGHT CLICK|grab a yellow hook", "W / S|pump to swing higher", "SHIFT / CTRL|climb up / let out rope", "SPACE|let go (you keep your speed)", "RIGHT CLICK again|drop straight down" },
                body = "Aim at a yellow hook and right-click. You drop down, then swing back up. Pump with W/S like a playground swing, and let go at the TOP of the swing to fly across." },
            new BookPage { title = "THE UTILITY PACK", img = "guide_magnet", anim = "magnet",
                keys = new[] { "1|magnetic hand - pull, drag, carry power", "2|grappling hook - swing over sludge", "3|laser cutter - stun an MX", "", "Only the module in your hand works" },
                body = "Your right arm carries all three modules. Press 1, 2 or 3 and the arm drops out of view while the pack swaps, then comes back up. The task bar at the bottom of the screen shows the module in your hand and its meter." },
            new BookPage { title = "GENERATORS", img = "guide_generator", anim = "generator",
                keys = new[] { "1. PULL THE CORD|drag the mouse DOWN, hard and fast (3 good pulls)", "2. BUTTON PANEL|click every OFF button until all are ON", "3. CRANK|spin the mouse in circles" },
                body = "Dead machines need power. Start a generator in 3 steps - but it's LOUD, and every MX nearby will hear it. When it runs, a glowing cable shows what it powers." },
            new BookPage { title = "THE MASK", img = "guide_mask", anim = "",
                keys = new[] { "M|put the mask on / off", "", "Watch the mask bar" },
                body = "With the MX mask on, the Pups think you're one of them: they can't see you and won't attack. It only lasts a short time, and it doesn't fool every MX." },
            new BookPage { title = "TAPES & VHS", img = "guide_tape", anim = "",
                keys = new[] { "HOLD E|pull in a cassette", "E|at its matching VHS station", "TAB|security cameras (needs battery)" },
                body = "Old tapes are hidden all over the factory. Each one plays at its own VHS station - they tell you what really happened at Life Co." },
        };

        static readonly System.Collections.Generic.Dictionary<string, Texture2D> bookImgs = new System.Collections.Generic.Dictionary<string, Texture2D>();
        static Texture2D BookImg(string n)
        {
            if (string.IsNullOrEmpty(n)) return null;
            if (!bookImgs.TryGetValue(n, out var t) || t == null) { t = Resources.Load<Texture2D>("Guide/" + n); bookImgs[n] = t; }
            return t;
        }

        public void OpenBook(int page) { bookPage = Mathf.Clamp(page, 0, BOOK.Length - 1); ui = "book"; Sfx.Play("whoosh", 0.3f, 1.6f); }

        // called every frame from TickPlay
        void BookTick()
        {
            if (ui == "book")
            {
                // With a pad, D-pad moves the visible page-button focus; A activates the focused
                // button. Keyboard A/D and left/right keep their old page-turn behavior.
                if (Inp.Down(K.D) || (!PlatformInput.GamepadActive && Inp.Down(K.Right))) bookPage = Mathf.Min(BOOK.Length - 1, bookPage + 1);
                if (Inp.Down(K.A) || (!PlatformInput.GamepadActive && Inp.Down(K.Left))) bookPage = Mathf.Max(0, bookPage - 1);
                // With a pad, A belongs to the focused page button; B (mapped to Esc)
                // closes the book. Keyboard E/Enter keep their old close behavior.
                if (Inp.Down(K.H) || Inp.Down(K.Esc) || (!PlatformInput.GamepadActive && (Inp.Down(K.E) || Inp.Down(K.Enter)))) CloseUI();
                return;
            }
            if (ui == "" && Inp.Down(K.H)) OpenBook(bookPage);
            // the first time you hold the grappling hook, the book opens on the hook page
            if (!bookAutoShown && player.hasGrapple && tutStep == 7) { bookAutoShown = true; OpenBook(3); }
        }

        void DrawBook(float w, float h)
        {
            Box(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.7f));
            float bw = Mathf.Min(w - 80, 1180), bh = Mathf.Min(h - 80, 640);
            var r = new Rect((w - bw) / 2, (h - bh) / 2, bw, bh);
            // cover + two pages
            Box(new Rect(r.x - 14, r.y - 14, r.width + 28, r.height + 28), new Color(0.32f, 0.05f, 0.45f));
            Box(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), BRAND_GOLD * 0.8f);
            var left = new Rect(r.x, r.y, r.width / 2 - 4, r.height);
            var right = new Rect(r.x + r.width / 2 + 4, r.y, r.width / 2 - 4, r.height);
            Box(left, new Color(0.96f, 0.93f, 0.84f)); Box(right, new Color(0.96f, 0.93f, 0.84f));
            Box(new Rect(r.x + r.width / 2 - 4, r.y, 8, r.height), new Color(0.6f, 0.52f, 0.4f));
            var pg = BOOK[bookPage];
            var ink = new Color(0.18f, 0.12f, 0.08f);
            var hStyle = new GUIStyle(sMid) { alignment = TextAnchor.MiddleLeft, fontSize = 30 };
            Lbl(new Rect(left.x + 26, left.y + 14, left.width - 52, 30), "LIFE CO. EMPLOYEE HANDBOOK", new GUIStyle(sSmall) { fontStyle = FontStyle.Bold }, new Color(0.45f, 0.1f, 0.6f));
            Lbl(new Rect(left.x + 26, left.y + 44, left.width - 52, 44), pg.title, hStyle, ink);
            // the controls: a key cap and what it does
            float y = left.y + 108;
            var cap = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false, fontSize = 15 };
            var desc = new GUIStyle(sText) { fontSize = 17 };
            foreach (var k in pg.keys)
            {
                if (k == "") { y += 10; continue; }
                var parts = k.Split('|');
                if (parts.Length == 1) { GUI.color = ink; GUI.Label(new Rect(left.x + 30, y, left.width - 60, 26), parts[0], desc); GUI.color = Color.white; y += 32; continue; }
                float cw = Mathf.Max(70, cap.CalcSize(new GUIContent(parts[0])).x + 22);
                Box(new Rect(left.x + 30, y + 3, cw, 30), new Color(0.15f, 0.12f, 0.16f));
                Box(new Rect(left.x + 30, y, cw, 30), new Color(0.3f, 0.26f, 0.32f));
                GUI.color = Color.white; GUI.Label(new Rect(left.x + 30, y, cw, 30), parts[0], cap);
                GUI.color = ink; GUI.Label(new Rect(left.x + 30 + cw + 14, y + 2, left.width - cw - 80, 50), parts[1], desc); GUI.color = Color.white;
                y += 44;
            }
            GUI.color = ink;
            GUI.Label(new Rect(left.x + 30, Mathf.Max(y + 10, left.yMax - 190), left.width - 60, 160), pg.body, new GUIStyle(sText) { fontSize = 17 });
            GUI.color = Color.white;
            // right page: a real photo from the factory, with a little animated example under it
            var img = BookImg(pg.img);
            float iw = right.width - 50, ih = iw * 9f / 16f;
            var ir = new Rect(right.x + 25, right.y + 30, iw, Mathf.Min(ih, right.height * 0.55f));
            Box(new Rect(ir.x - 6, ir.y - 6, ir.width + 12, ir.height + 30), Color.white);
            if (img != null) GUI.DrawTexture(ir, img, ScaleMode.ScaleAndCrop);
            else Box(ir, new Color(0.2f, 0.2f, 0.22f));
            GUI.color = new Color(0.3f, 0.3f, 0.3f);
            GUI.Label(new Rect(ir.x, ir.yMax + 2, ir.width, 22), "fig. " + (bookPage + 1) + " - " + pg.title.ToLower(), new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Italic });
            GUI.color = Color.white;
            var ar = new Rect(right.x + 25, ir.yMax + 36, right.width - 50, right.yMax - ir.yMax - 60);
            DrawBookAnim(pg.anim, ar, ink);
            // page turning
            var nav = new GUIStyle(sBtn) { fontSize = 18 };
            if (bookPage > 0 && PlatformUI.Button(new Rect(left.x + 20, left.yMax - 44, 120, 34), "< prev", nav)) bookPage--;
            if (bookPage < BOOK.Length - 1 && PlatformUI.Button(new Rect(right.xMax - 140, right.yMax - 44, 120, 34), "next >", nav)) bookPage++;
            Lbl(new Rect(r.x, r.yMax + 18, r.width, 24), "page " + (bookPage + 1) + " / " + BOOK.Length + "   -   A / D to turn   -   H or E to close", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter }, new Color(1f, 1f, 1f, 0.8f));
        }

        // little looping drawings that show the motion: the swing, the cord pull and crank, the magnet pull
        void DrawBookAnim(string kind, Rect r, Color ink)
        {
            if (kind == "") return;
            float t = Time.unscaledTime;
            Box(r, new Color(0.9f, 0.86f, 0.75f));
            var mid = new Vector2(r.center.x, r.y + 12);
            if (kind == "swing")
            {
                // a hook, a rope and a little figure swinging, with the "let go here!" moment at the top
                Box(new Rect(mid.x - 8, mid.y - 6, 16, 12), BRAND_GOLD);
                float len = r.height - 40, a = Mathf.Sin(t * 2.2f) * 55f;
                Line(mid, a, len, 3f, ink);
                var end = mid + new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad)) * len;
                Box(new Rect(end.x - 9, end.y - 9, 18, 26), BRAND_PURPLE);
                Box(new Rect(end.x - 7, end.y - 22, 14, 14), new Color(0.95f, 0.8f, 0.65f));
                bool top = Mathf.Abs(a) > 48f;
                Lbl(new Rect(r.x + 8, r.yMax - 28, r.width - 16, 24), top ? "TOP OF THE SWING - press SPACE now!" : (Mathf.Cos(t * 2.2f) > 0 ? "pump W  >>>" : "<<<  pump S"), new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold }, top ? BRAND_RED : ink);
            }
            else if (kind == "generator")
            {
                int stage = Mathf.FloorToInt(t / 2.5f) % 3;
                float k = Mathf.Repeat(t, 2.5f) / 2.5f;
                var c = new Vector2(r.center.x, r.center.y - 6);
                if (stage == 0)
                {
                    float pull = Mathf.Repeat(k * 3f, 1f);
                    Box(new Rect(c.x - 40, r.y + 14, 80, 40), new Color(0.75f, 0.15f, 0.12f));
                    Box(new Rect(c.x - 2, r.y + 54, 4, 10 + pull * (r.height - 110)), ink);
                    Box(new Rect(c.x - 22, r.y + 64 + pull * (r.height - 110), 44, 12), ink);
                    Lbl(new Rect(r.x, r.yMax - 28, r.width, 24), "1. drag the mouse DOWN - fast!", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold }, ink);
                }
                else if (stage == 1)
                {
                    for (int i = 0; i < 8; i++)
                    {
                        bool on = i < Mathf.FloorToInt(k * 9f) || i % 3 == 0;
                        var b = new Rect(c.x - 130 + (i % 4) * 66, r.y + 18 + (i / 4) * 54, 54, 44);
                        Box(b, on ? new Color(0.2f, 0.8f, 0.3f) : new Color(0.7f, 0.15f, 0.12f));
                        Lbl(b, on ? "ON" : "OFF", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold }, Color.white);
                    }
                    Lbl(new Rect(r.x, r.yMax - 28, r.width, 24), "2. click every OFF button", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold }, ink);
                }
                else
                {
                    float rad = Mathf.Min(r.height * 0.32f, 60f), a = t * 400f;
                    for (int i = 0; i < 24; i++) { float q = i / 24f * Mathf.PI * 2f; Box(new Rect(c.x + Mathf.Cos(q) * rad - 2, c.y + Mathf.Sin(q) * rad - 2, 4, 4), ink); }
                    Line(c, a, rad, 5f, BRAND_RED);
                    var e = c + new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad)) * rad;
                    Box(new Rect(e.x - 8, e.y - 8, 16, 16), BRAND_GOLD);
                    Lbl(new Rect(r.x, r.yMax - 28, r.width, 24), "3. spin the mouse in circles", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold }, ink);
                }
            }
            else if (kind == "magnet")
            {
                float k = Mathf.Repeat(t, 2f) / 2f;
                float hx = r.x + 40, ix = Mathf.Lerp(r.xMax - 60, hx + 70, Mathf.SmoothStep(0, 1, k));
                Box(new Rect(hx, r.center.y - 24, 50, 48), BRAND_CYAN);
                Box(new Rect(ix, r.center.y - 14, 34, 28), BRAND_GOLD);
                for (int i = 0; i < 4; i++) Box(new Rect(hx + 60 + i * 22 + Mathf.Repeat(t * 60f, 22f), r.center.y - 2, 10, 4), new Color(0.35f, 0.8f, 1f, 0.7f));
                Lbl(new Rect(r.x, r.yMax - 28, r.width, 24), "HOLD E - the item flies to your hands", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold }, ink);
            }
        }

        static void Line(Vector2 from, float angleDeg, float len, float thick, Color c)
        {
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(-angleDeg, from);
            Box(new Rect(from.x - thick / 2, from.y, thick, len), c);
            GUI.matrix = m;
        }
    }
}
