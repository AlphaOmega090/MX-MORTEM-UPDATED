// MX Mortem - puzzles you use with your own hands, in the world, like Poppy Playtime: no pop-up screens.
// Look at a button and press E (or click). The keypad has a real LCD and buttons; the memory board is a big
// carnival-style "MEMORY MATCH!" machine whose pads light up for real.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public partial class Game
    {
        public class Pad
        {
            public Puzzle p;
            public Collider col;
            public string key, label;
            public int idx = -1;
            public Renderer r;
            public Material off, on, hover;
            public Light glow;
            public float flash;
        }

        readonly List<Pad> pads = new List<Pad>();
        readonly Dictionary<Puzzle, TextMesh> screens = new Dictionary<Puzzle, TextMesh>();
        readonly Dictionary<Puzzle, List<Renderer>> marquees = new Dictionary<Puzzle, List<Renderer>>();
        readonly Dictionary<Puzzle, List<Renderer>> roundLamps = new Dictionary<Puzzle, List<Renderer>>();
        Pad hoverPad;
        Puzzle simonP, keyP;
        Puzzle lightsP;            // SESSION QF11: the stage-light cue board
        int lightsPos;
        Material bulbOn, bulbOff, lampOn, lampOff;

        Pad AddPad(Puzzle p, Transform parent, PrimitiveType shape, Vector3 pos, Vector3 size, Quaternion rot, Color c, string key, string label, int idx)
        {
            var g = MX.Prim(shape, parent, pos, size, MX.Mat(c * 0.45f, 0.6f), true);
            g.transform.localRotation = rot;
            var col = g.GetComponent<Collider>();
            col.isTrigger = true;
            var pad = new Pad
            {
                p = p, col = col, key = key, label = label, idx = idx, r = g.GetComponent<Renderer>(),
                off = MX.Mat(c * 0.45f, 0.6f), on = MX.Mat(c, 0.6f, 3.5f), hover = MX.Mat(Color.Lerp(c, Color.white, 0.25f) * 0.8f, 0.6f, 0.9f)
            };
            pads.Add(pad);
            return pad;
        }

        // ---------------------------------------------------------------- the keypad
        void BuildKeypad3D(Puzzle p, Transform t, Material metal)
        {
            var dark = MX.Mat(new Color(0.12f, 0.12f, 0.14f), 0.5f, 0f, 0.7f);
            var yellow = MX.Mat(new Color(0.95f, 0.75f, 0.1f), 0.5f);
            // post and base plate
            MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.02f, 0), new Vector3(0.5f, 0.04f, 0.5f), metal);
            MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.45f, 0.04f), new Vector3(0.14f, 0.85f, 0.14f), metal);
            // housing with a yellow safety frame
            MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.28f, 0.03f), new Vector3(0.62f, 1.0f, 0.16f), yellow);
            MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.28f, -0.01f), new Vector3(0.54f, 0.92f, 0.12f), dark);
            // LCD
            MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.62f, -0.075f), new Vector3(0.44f, 0.16f, 0.02f), MX.Mat(new Color(0.05f, 0.25f, 0.1f), 0.9f, 0.6f));
            var lcd = MX.Text(t, new Vector3(0, 1.62f, -0.09f), "----", new Color(0.45f, 1f, 0.55f), 0.012f, 96);
            screens[p] = lcd;
            // 4 x 3 buttons
            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0", "OK" };
            for (int i = 0; i < 12; i++)
            {
                float x = -0.15f + (i % 3) * 0.15f, y = 1.42f - (i / 3) * 0.14f;
                Color c = keys[i] == "C" ? new Color(0.9f, 0.2f, 0.15f) : keys[i] == "OK" ? new Color(0.2f, 0.85f, 0.3f) : new Color(0.75f, 0.75f, 0.78f);
                AddPad(p, t, PrimitiveType.Cube, new Vector3(x, y, -0.085f), new Vector3(0.12f, 0.11f, 0.04f), Quaternion.identity, c, keys[i], keys[i] == "C" ? "CLEAR" : keys[i] == "OK" ? "ENTER" : keys[i], i);
                MX.Text(t, new Vector3(x, y, -0.108f), keys[i], new Color(0.08f, 0.08f, 0.08f), keys[i].Length > 1 ? 0.007f : 0.01f, 96);
            }
            MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.88f, -0.075f), new Vector3(0.44f, 0.07f, 0.01f), MX.Mat(new Color(0.85f, 0.82f, 0.7f), 0.3f));
            MX.Text(t, new Vector3(0, 0.88f, -0.082f), "LIFE CO. SECURE ACCESS", new Color(0.15f, 0.05f, 0.25f), 0.0045f, 96);
            p.lamp = MX.Prim(PrimitiveType.Sphere, t, new Vector3(0, 1.86f, 0), Vector3.one * 0.12f, MX.Mat(Color.red, 0.5f, 2f)).GetComponent<Renderer>();
            for (int i = 0; i < 3; i++)   // lamp cage
                MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.86f, 0), new Vector3(0.15f, 0.015f, 0.15f), metal).transform.localRotation = Quaternion.Euler(i * 60f, 0, 0);
        }

        // ---------------------------------------------------------------- the memory board
        void BuildSimon3D(Puzzle p, Transform t, Material metal)
        {
            // the stage board lives at tile (74,42) on the proscenium, but its root faces sideways and
            // sits behind a structural post: the visual is re-hung in front of that post, square to the
            // seats. The tile, the flag and the puzzle logic stay exactly where they were.
            if (p.id == "stage_board")
            {
                var face = new GameObject("stage_board_face").transform;
                face.SetParent(t, false);
                // pads land 3.9-4.45 m up, 2.5 m off the stage centre line: that is the nearest spot on the
                // proscenium the walkable stair ramp to the stage does not cut off from the seats
                face.position = t.position + new Vector3(-3.75f, 1.38f, -2.5f);
                face.rotation = Quaternion.LookRotation(Vector3.right, Vector3.up);  // its front faces the seats
                t = face;
                var glow = new GameObject("stage_board_glow");
                glow.transform.SetParent(face, false);
                glow.transform.localPosition = new Vector3(0f, 1.05f, -1.5f);
                var pl = glow.AddComponent<Light>();
                pl.type = LightType.Point;
                pl.range = 7f;
                pl.intensity = 2.1f;
                pl.color = new Color(1f, 0.90f, 0.74f);
                pl.shadows = LightShadows.None;
            }
            var purple = MX.Mat(new Color(0.32f, 0.02f, 0.48f), 0.45f);
            var gold = MX.Mat(new Color(0.85f, 0.65f, 0.2f), 0.7f, 0f, 0.9f);
            var dark = MX.Mat(new Color(0.07f, 0.06f, 0.09f), 0.5f);
            var chrome = MX.Mat(new Color(0.8f, 0.8f, 0.82f), 0.85f, 0f, 1f);
            // the stage board is mounted 1.45 m up the proscenium: a dark backing frame carries it down
            // to the deck so it reads as one piece of scenery instead of a floating cabinet
            if (p.id == "stage_board")
            {
                MX.Prim(PrimitiveType.Cube, t, new Vector3(0f, -0.70f, 0.12f), new Vector3(1.52f, 1.55f, 0.06f), dark);
                MX.Prim(PrimitiveType.Cube, t, new Vector3(0f, -1.48f, 0.06f), new Vector3(1.70f, 0.12f, 0.30f), metal);
                foreach (float sx in new[] { -0.66f, 0.66f })
                    MX.Prim(PrimitiveType.Cube, t, new Vector3(sx, -0.75f, 0.07f), new Vector3(0.08f, 1.5f, 0.10f), metal);
            }
            // legs and cabinet
            foreach (float sx in new[] { -0.62f, 0.62f })
                MX.Prim(PrimitiveType.Cube, t, new Vector3(sx, 0.35f, 0.05f), new Vector3(0.1f, 0.7f, 0.1f), metal);
            MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.35f, 0.04f), new Vector3(1.5f, 1.45f, 0.2f), gold);
            MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.35f, 0f), new Vector3(1.38f, 1.33f, 0.2f), purple);
            // marquee with chasing bulbs
            MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 2.28f, 0.04f), new Vector3(1.7f, 0.45f, 0.22f), gold);
            MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 2.28f, -0.03f), new Vector3(1.56f, 0.33f, 0.2f), MX.Mat(new Color(0.75f, 0.08f, 0.12f), 0.5f));
            // SESSION QF10: cache boards carry their own name (the stage board keeps MEMORY MATCH!).
            string head = J.GS(p.d, "title", "MEMORY MATCH!");
            MX.Text(t, new Vector3(0, 2.28f, -0.14f), head, new Color(1f, 0.88f, 0.35f), head.Length > 14 ? 0.015f : 0.022f, 96);
            bulbOn = MX.Mat(new Color(1f, 0.9f, 0.55f), 0.5f, 3f);
            bulbOff = MX.Mat(new Color(0.35f, 0.3f, 0.2f), 0.5f);
            var bulbs = new List<Renderer>();
            for (int i = 0; i < 14; i++)
            {
                float u = i / 13f;
                bulbs.Add(MX.Prim(PrimitiveType.Sphere, t, new Vector3(-0.8f + u * 1.6f, 2.53f, -0.1f), Vector3.one * 0.07f, bulbOff).GetComponent<Renderer>());
                bulbs.Add(MX.Prim(PrimitiveType.Sphere, t, new Vector3(-0.8f + u * 1.6f, 2.03f, -0.1f), Vector3.one * 0.07f, bulbOff).GetComponent<Renderer>());
            }
            marquees[p] = bulbs;
            // four big domed pads in chrome rings
            Color[] sc = { new Color(0.95f, 0.18f, 0.18f), new Color(0.2f, 0.85f, 0.3f), new Color(0.2f, 0.45f, 1f), new Color(1f, 0.85f, 0.15f) };
            string[] names = { "RED", "GREEN", "BLUE", "YELLOW" };
            var rot = Quaternion.Euler(90, 0, 0);
            for (int i = 0; i < 4; i++)
            {
                var pos = new Vector3(-0.33f + (i % 2) * 0.66f, 1.62f - (i / 2) * 0.55f, -0.11f);
                MX.Prim(PrimitiveType.Cylinder, t, pos + new Vector3(0, 0, 0.01f), new Vector3(0.5f, 0.02f, 0.5f), chrome).transform.localRotation = rot;
                MX.Prim(PrimitiveType.Cylinder, t, pos, new Vector3(0.46f, 0.02f, 0.46f), dark).transform.localRotation = rot;
                var pad = AddPad(p, t, PrimitiveType.Sphere, pos + new Vector3(0, 0, -0.03f), new Vector3(0.4f, 0.4f, 0.12f), Quaternion.identity, sc[i], i.ToString(), names[i], i);
                var l = new GameObject("pad_glow").AddComponent<Light>();
                l.transform.SetParent(t, false);
                l.transform.localPosition = pos + new Vector3(0, 0, -0.5f);
                l.type = LightType.Point; l.range = 3.5f; l.intensity = 2.5f; l.color = sc[i]; l.shadows = LightShadows.None; l.enabled = false;
                pad.glow = l;
            }
            // message screen and round lamps
            MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.78f, -0.11f), new Vector3(1.1f, 0.2f, 0.02f), MX.Mat(new Color(0.03f, 0.05f, 0.08f), 0.9f, 0.3f));
            screens[p] = MX.Text(t, new Vector3(0, 0.78f, -0.125f), "PRESS ANY PAD TO PLAY!", new Color(0.6f, 0.95f, 1f), 0.0065f, 96);
            lampOn = MX.Mat(new Color(0.3f, 1f, 0.4f), 0.5f, 3f);
            lampOff = MX.Mat(new Color(0.15f, 0.2f, 0.15f), 0.5f);
            var rl = new List<Renderer>();
            int rounds = Mathf.Max(1, J.L(J.Get(p.d, "rounds")).Count);
            for (int i = 0; i < rounds; i++)
                rl.Add(MX.Prim(PrimitiveType.Sphere, t, new Vector3((i - (rounds - 1) * 0.5f) * 0.14f, 1.95f, -0.11f), Vector3.one * 0.08f, lampOff).GetComponent<Renderer>());
            roundLamps[p] = rl;
            p.lamp = MX.Prim(PrimitiveType.Sphere, t, new Vector3(0.72f, 2.55f, -0.05f), Vector3.one * 0.14f, MX.Mat(Color.red, 0.5f, 2f)).GetComponent<Renderer>();
        }

        // ---------------------------------------------------------------- the stage-light cue board
        // Four coloured lamps on a lighting-desk panel. The cue sheet in the world gives the order;
        // a wrong lamp resets the sequence (no item is consumed, so it can never soft-lock).
        void BuildLights3D(Puzzle p, Transform t, Material metal)
        {
            var dark = MX.Mat(new Color(0.08f, 0.08f, 0.1f), 0.45f, 0f, 0.6f);
            var chrome = MX.Mat(new Color(0.75f, 0.76f, 0.8f), 0.85f, 0f, 1f);
            MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.02f, 0), new Vector3(0.7f, 0.04f, 0.55f), metal);
            MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.7f, 0.06f), new Vector3(0.22f, 1.4f, 0.22f), metal);
            // the desk: an angled face toward the room
            MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.5f, 0.04f), new Vector3(2.0f, 0.92f, 0.22f), dark);
            MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.5f, -0.075f), new Vector3(1.9f, 0.8f, 0.03f), MX.Mat(new Color(0.15f, 0.16f, 0.2f), 0.5f));
            string head = J.GS(p.d, "title", "STAGE LIGHT CUE");
            MX.Text(t, new Vector3(0, 1.9f, -0.1f), head, new Color(1f, 0.86f, 0.4f), 0.016f, 96);
            Color[] lc = { new Color(0.95f, 0.15f, 0.15f), new Color(1f, 0.62f, 0.08f), new Color(0.25f, 0.9f, 0.3f), new Color(0.2f, 0.45f, 1f) };
            string[] names = { "RED", "AMBER", "GREEN", "BLUE" };
            var rot = Quaternion.Euler(90, 0, 0);
            for (int i = 0; i < 4; i++)
            {
                var pos = new Vector3(-0.66f + i * 0.44f, 1.47f, -0.12f);
                MX.Prim(PrimitiveType.Cylinder, t, pos + new Vector3(0, 0, 0.02f), new Vector3(0.38f, 0.02f, 0.38f), chrome).transform.localRotation = rot;
                var pad = AddPad(p, t, PrimitiveType.Sphere, pos, new Vector3(0.3f, 0.3f, 0.14f), Quaternion.identity, lc[i], i.ToString(), names[i], i);
                var gl = new GameObject("lamp_glow").AddComponent<Light>();
                gl.transform.SetParent(t, false);
                gl.transform.localPosition = pos + new Vector3(0, 0, -0.35f);
                gl.type = LightType.Point; gl.range = 3.5f; gl.intensity = 2.2f; gl.color = lc[i]; gl.shadows = LightShadows.None; gl.enabled = false;
                pad.glow = gl;
            }
            MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.02f, -0.1f), new Vector3(1.2f, 0.2f, 0.02f), MX.Mat(new Color(0.03f, 0.06f, 0.04f), 0.9f, 0.3f));
            screens[p] = MX.Text(t, new Vector3(0, 1.02f, -0.115f), "CUE 0/4", new Color(0.55f, 1f, 0.6f), 0.008f, 96);
            p.lamp = MX.Prim(PrimitiveType.Sphere, t, new Vector3(0.82f, 2.05f, -0.02f), Vector3.one * 0.13f, MX.Mat(Color.red, 0.5f, 2f)).GetComponent<Renderer>();
        }

        // ---------------------------------------------------------------- pressing things
        void PressPad(Pad pad)
        {
            var p = pad.p;
            pad.flash = 0.15f;
            // a board that needs power (a generator, a fuse box...) stays dead until it has it
            if (J.Has(p.d, "need") && !Flag(J.GS(p.d, "need")))
            {
                Say(p.type == "simon" ? "The board is dead. The stage has no power - find the generator." : "It's dead. Something else needs power first.", 2.5f);
                Sfx.Play("buzz", 0.4f);
                return;
            }
            if (p.type == "keypad")
            {
                if (PadDone(p.d)) { Say("Unlocked.", 1.5f); return; }
                if (keyP != p) { keyP = p; keyEntry = ""; }
                uiPuzzle = p;
                KeypadPress(pad.key);
                uiPuzzle = null;
            }
            else if (p.type == "simon")
            {
                if (Flag(J.GS(p.d, "flag"))) { Say("The board shows a smiley face.", 1.5f); return; }
                if (simonP != p || simonPhase == "") StartSimon(p);
                else { uiPuzzle = p; SimonPress(pad.idx); }
            }
            else if (p.type == "lights")
            {
                if (Flag(J.GS(p.d, "flag"))) { Say("The stage lights hold their cue.", 1.5f); return; }
                if (lightsP != p) { lightsP = p; lightsPos = 0; }
                var seq = J.L(J.Get(p.d, "seq"));
                int want = lightsPos < seq.Count ? J.I(seq[lightsPos]) : -1;
                if (pad.idx != want)
                {
                    lightsPos = 0; Sfx.Play("buzz", 1f); Shake(0.2f); Alert(14f);
                    Say("Wrong lamp. The cue resets - try again.", 2.5f);
                }
                else
                {
                    lightsPos++;
                    Sfx.Play("tone" + pad.idx, 0.6f);
                    if (seq.Count > 0 && lightsPos >= seq.Count)
                    {
                        SetFlag(J.GS(p.d, "flag"));
                        Sfx.Play("chime", 1f);
                        Say("The stage lights lock in. The Hook Yard door opens.", 3f);
                    }
                }
            }
        }

        void StartSimon(Puzzle p)
        {
            simonP = p;
            uiPuzzle = p;
            SimonNew();
        }

        void Puzzles3D(float dt)
        {
            pads.RemoveAll(x => x.col == null);
            hoverPad = null;
            if (ui == "" && !player.hidden && player.cam != null)
            {
                var cam = player.cam.transform;
                var ray = new Ray(cam.position, cam.forward);
                // pads are pressed with your own hands, so the reach is arm's length - except the memory
                // board, which hangs on the proscenium above the stage floor and has to be aimed at from
                // the seats below it (SESSION P: it could be seen from there but was out of reach)
                float best = float.MaxValue;
                foreach (var pad in pads)
                {
                    float reach = pad.p != null && pad.p.type == "simon" ? 7f : 2.4f;
                    RaycastHit hit;
                    if (pad.col.Raycast(ray, out hit, reach) && hit.distance < best) { best = hit.distance; hoverPad = pad; }
                }
            }
            player.noLaser = hoverPad != null;
            if (hoverPad != null && ui == "" && Inp.MouseDown(0)) PressPad(hoverPad);
            // number keys work while you stand at a keypad
            if (ui == "")
            {
                Puzzle near = null;
                foreach (var kv in screens)
                    if (kv.Key.type == "keypad" && kv.Key.go != null && MX.Flat(player.transform.position, kv.Key.go.transform.position) < 2.2f) near = kv.Key;
                if (near != null && !Flag("door_" + J.GS(near.d, "door")))
                {
                    string k = null;
                    for (int i = 0; i < 10; i++) if (Inp.Down(i == 0 ? K.N0 : K.N1 + (i - 1))) k = i.ToString();
                    if (Inp.Down(K.Back)) k = "C";
                    if (Inp.Down(K.Enter)) k = "OK";
                    if (k != null) foreach (var pad in pads) if (pad.p == near && pad.key == k) { PressPad(pad); break; }
                }
            }
            keyErr -= dt;
            // the memory game runs live on the board
            if (simonP != null)
            {
                // the memory board hangs on the proscenium ABOVE the stage floor, with its tile (and
                // therefore its root) behind the pads: measure how far away the player is from the pads
                // themselves, or you could only ever play it standing behind the cabinet (SESSION P)
                Vector3 simonAt = simonP.go != null ? simonP.go.transform.position : player.transform.position;
                {
                    Vector3 ps = Vector3.zero; int pn = 0;
                    foreach (var pad in pads) if (pad.p == simonP && pad.r != null) { ps += pad.r.bounds.center; pn++; }
                    if (pn > 0) simonAt = ps / pn;
                }
                if (simonP.go == null || MX.Flat(player.transform.position, simonAt) > 6f) { simonPhase = ""; simonP = null; uiPuzzle = null; }
                else
                {
                    var keep = simonP;
                    uiPuzzle = simonP;
                    SimonTick(dt);
                    if (uiPuzzle == null) simonP = null;   // won: the board is done
                    else uiPuzzle = null;
                    if (simonP == null && Flag(J.GS(keep.d, "flag"))) simonPhase = "";
                }
            }
            // visuals: pads, glows, screens, marquee chase, round lamps
            foreach (var pad in pads)
            {
                pad.flash -= dt;
                bool lit = (pad.p.type == "simon" && simonP == pad.p && simonLit == pad.idx) || pad.flash > 0f;
                var m = lit ? pad.on : (pad == hoverPad ? pad.hover : pad.off);
                if (pad.r.sharedMaterial != m) pad.r.sharedMaterial = m;
                if (pad.glow != null) pad.glow.enabled = lit;
            }
            foreach (var kv in screens)
            {
                var p = kv.Key;
                if (kv.Value == null) continue;
                string txt;
                if (p.type == "keypad")
                    txt = PadDone(p.d) ? "OPEN" : keyErr > 0f && keyP == p ? "ERROR" : (keyP == p && keyEntry != "" ? keyEntry.PadRight(4, '_') : "----");
                else if (p.type == "lights")
                    txt = Flag(J.GS(p.d, "flag")) ? "CUE SOLVED" : "CUE " + Mathf.Clamp(lightsPos, 0, 4) + "/" + J.L(J.Get(p.d, "seq")).Count;
                else
                    txt = Flag(J.GS(p.d, "flag")) ? "YOU WIN!  :)" : simonP == p && simonMsg != "" ? simonMsg.ToUpper() : "PRESS ANY PAD TO PLAY!";
                if (kv.Value.text != txt) kv.Value.text = txt;
                if (p.type == "keypad") kv.Value.color = txt == "ERROR" ? new Color(1f, 0.35f, 0.3f) : new Color(0.45f, 1f, 0.55f);
            }
            int step = Mathf.FloorToInt(Time.time * 7f);
            foreach (var kv in marquees)
            {
                bool solved = Flag(J.GS(kv.Key.d, "flag"));
                for (int i = 0; i < kv.Value.Count; i++)
                {
                    bool on = solved || (simonP == kv.Key ? ((i / 2 + step) % 3 == 0) : ((i / 2 + step / 2) % 4 == 0));
                    var m = on ? bulbOn : bulbOff;
                    if (kv.Value[i] != null && kv.Value[i].sharedMaterial != m) kv.Value[i].sharedMaterial = m;
                }
            }
            foreach (var kv in roundLamps)
            {
                int done = Flag(J.GS(kv.Key.d, "flag")) ? kv.Value.Count : (simonP == kv.Key ? simonRound : 0);
                for (int i = 0; i < kv.Value.Count; i++)
                {
                    var m = i < done ? lampOn : lampOff;
                    if (kv.Value[i] != null && kv.Value[i].sharedMaterial != m) kv.Value[i].sharedMaterial = m;
                }
            }
        }
    }
}
