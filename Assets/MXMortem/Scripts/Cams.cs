// MX Mortem - the security cameras, FNAF style: a live grainy feed from a camera up in the corner of each room,
// "CAM 04 - KITCHEN" in the corner, REC, the time, static when you flip cams, and a map in the bottom-right
// with a button per camera. Hold C to watch; click a camera, or A/D / arrows / number keys to flip.
// Omega 090 and Sudden never show up on the feed (they're on a layer the security camera can't see).
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public partial class Game
    {
        class SecCam { public string id, name; public Vector3 pos, look; public Vector2Int tile; }
        readonly List<SecCam> secCams = new List<SecCam>();
        Camera secCam; Light secFill; RenderTexture secRT; Texture2D secNoise;
        int camIdx; float camStatic, noiseT, camGlitchT;
        const int NOCAM_LAYER = 30;

        void BuildSecCams()
        {
            secCams.Clear();
            var lv = level;
            foreach (var kv in J.D(MXData.Map["areas"]))
            {
                if (!AreaDressing.NAMES.ContainsKey(kv.Key)) continue;
                var a = J.L(kv.Value); int x = (int)J.F(a[0]), y = (int)J.F(a[1]), w = (int)J.F(a[2]), h = (int)J.F(a[3]);
                var center = new Vector2(x + w * 0.5f, y + h * 0.5f);
                // try all four corners of the room; keep the one that sees the most open floor on the way to the middle
                Vector2Int best = new Vector2Int(-1, -1); float bs = -1f;
                var corners = new[] { new Vector2Int(x, y), new Vector2Int(x + w - 1, y), new Vector2Int(x, y + h - 1), new Vector2Int(x + w - 1, y + h - 1) };
                foreach (var cn in corners)
                {
                    Vector2Int ct = new Vector2Int(-1, -1); float cd = 1e9f;
                    for (int yy = Mathf.Max(y, cn.y - 5); yy <= Mathf.Min(y + h - 1, cn.y + 5); yy++)
                        for (int xx = Mathf.Max(x, cn.x - 5); xx <= Mathf.Min(x + w - 1, cn.x + 5); xx++)
                        {
                            var t = new Vector2Int(xx, yy);
                            if (!lv.Walkable(t)) continue;
                            float d = Mathf.Abs(xx - cn.x) + Mathf.Abs(yy - cn.y);
                            if (d < cd) { cd = d; ct = t; }
                        }
                    if (ct.x < 0) continue;
                    // score: how far you can see toward the middle before hitting a wall, plus open floor around the sight line
                    Vector2 a0 = new Vector2(ct.x + 0.5f, ct.y + 0.5f), dir = (center - a0); float len = dir.magnitude; if (len < 0.5f) continue; dir /= len;
                    float score = 0f;
                    for (float k = 0.5f; k < len * 1.6f; k += 0.5f)
                    {
                        var pp = a0 + dir * k; var tt = new Vector2Int(Mathf.FloorToInt(pp.x), Mathf.FloorToInt(pp.y));
                        if (lv.IsWall(tt)) break;
                        score += 1f;
                        var side = new Vector2(-dir.y, dir.x) * Mathf.Min(k * 0.6f, 6f);
                        if (lv.Walkable(Vector2Int.FloorToInt(pp + side))) score += 0.5f;
                        if (lv.Walkable(Vector2Int.FloorToInt(pp - side))) score += 0.5f;
                    }
                    if (score > bs) { bs = score; best = ct; }
                }
                if (best.x < 0) continue;
                float ch = Mathf.Min(lv.Ceil(best) - 0.45f, 4.6f);
                secCams.Add(new SecCam { id = kv.Key, name = AreaDressing.NAMES[kv.Key], tile = best,
                    pos = MX.W(new Vector2(best.x + 0.1f, best.y + 0.1f), ch), look = MX.W(center, 0.6f) });
            }
            // number them top-to-bottom, left-to-right like a real cam layout
            secCams.Sort((p, q) => { int ra = p.tile.y / 12, rb = q.tile.y / 12; return ra != rb ? ra.CompareTo(rb) : p.tile.x.CompareTo(q.tile.x); });
        }

        void SecCamSetup()
        {
            if (secCam != null) return;
            var go = new GameObject("SecurityCam");
            secCam = go.AddComponent<Camera>();
            secCam.fieldOfView = 78f; secCam.nearClipPlane = 0.1f; secCam.farClipPlane = 120f;
            secCam.cullingMask = ~(1 << NOCAM_LAYER) & ~(1 << ViewModel.LAYER);   // never the held arms
            secCam.clearFlags = CameraClearFlags.SolidColor; secCam.backgroundColor = Color.black;
            secRT = new RenderTexture(640, 360, 24); secRT.filterMode = FilterMode.Bilinear;
            secCam.targetTexture = secRT;
            EnablePost(secCam);
            secCam.enabled = false;
            var lg = new GameObject("SecurityFill"); lg.transform.SetParent(go.transform, false);
            secFill = lg.AddComponent<Light>(); secFill.type = LightType.Point; secFill.range = 22f; secFill.intensity = 1.4f;
            secFill.color = new Color(0.75f, 0.9f, 1f); secFill.shadows = LightShadows.None; secFill.enabled = false;
            secNoise = new Texture2D(480, 270, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        }

        // every frame from UpdateUI
        void CamsTick(float dt)
        {
            bool open = ui == "cams" && state == "play";
            if (!open)
            {
                if (secCam != null && secCam.enabled) { secCam.enabled = false; secFill.enabled = false; Level.lampFocus = null; level.RelightNow(); }
                return;
            }
            if (secCams.Count == 0) BuildSecCams();
            if (secCams.Count == 0) return;
            SecCamSetup();
            if (!secCam.enabled) { secCam.enabled = true; secFill.enabled = true; camStatic = 0.35f; Sfx.Play("buzz", 0.15f, 2f); }
            // Omega and Sudden can't be seen by the cameras
            foreach (var e in enemies)
                if (e != null && (e.kind == "omega" || e.kind == "sudden") && e.gameObject.layer != NOCAM_LAYER)
                    foreach (var t in e.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = NOCAM_LAYER;
            int n = secCams.Count, was = camIdx;
            if (Inp.Down(K.D) || Inp.Down(K.Right)) camIdx = (camIdx + 1) % n;
            if (Inp.Down(K.A) || Inp.Down(K.Left)) camIdx = (camIdx + n - 1) % n;
            var nums = new[] { K.N1, K.N2, K.N3, K.N4, K.N5, K.N6, K.N7, K.N8, K.N9, K.N0 };
            for (int i = 0; i < nums.Length && i < n; i++) if (Inp.Down(nums[i])) camIdx = i;
            camIdx = Mathf.Clamp(camIdx, 0, n - 1);
            if (camIdx != was) FlipCam();
            var c = secCams[camIdx];
            // the camera slowly pans back and forth, like a motorised security cam
            float pan = Mathf.Sin(Time.unscaledTime * 0.35f) * 14f;
            secCam.transform.position = c.pos;
            secCam.transform.rotation = Quaternion.AngleAxis(pan, Vector3.up) * Quaternion.LookRotation(c.look - c.pos);
            if (Level.lampFocus != c.pos) { Level.lampFocus = c.pos; level.RelightNow(); }
            camStatic = Mathf.Max(0f, camStatic - dt);
            camGlitchT -= dt;
            if (camGlitchT <= 0f) camGlitchT = Random.Range(1.5f, 4f);
            noiseT -= dt;
            if (noiseT <= 0f)
            {
                noiseT = 0.05f;
                var px = secNoise.GetPixels32();
                for (int i = 0; i < px.Length; i++) { byte v = (byte)Random.Range(0, 255); px[i] = new Color32(v, v, v, 255); }
                secNoise.SetPixels32(px); secNoise.Apply(false);
            }
        }

        void FlipCam() { camStatic = 0.3f; Sfx.Play("tone0", 0.25f, 0.6f); }

        void DrawCams(float w, float h)
        {
            if (secCams.Count == 0 || secRT == null) { DrawCamsMap(w, h); return; }
            var c = secCams[camIdx];
            float t = Time.unscaledTime;
            // the feed: slightly desaturated and green-grey, with a little wobble
            Box(new Rect(0, 0, w, h), Color.black);
            float wob = camGlitchT < 0.12f ? Random.Range(-14f, 14f) : 0f;
            GUI.color = new Color(0.78f, 0.9f, 0.82f, 1f);
            GUI.DrawTexture(new Rect(wob, 0, w, h), secRT, ScaleMode.ScaleAndCrop);
            // grain always, a wall of static when switching
            float st = camStatic > 0f ? Mathf.Clamp01(camStatic / 0.3f) : 0f;
            GUI.color = new Color(1f, 1f, 1f, 0.045f + 0.9f * st);
            GUI.DrawTexture(new Rect(0, 0, w, h), secNoise, ScaleMode.StretchToFill);
            GUI.color = Color.white;
            // scanlines, a rolling bar, and a dark vignette at the edges
            for (float y = 0; y < h; y += 3) Box(new Rect(0, y, w, 1), new Color(0, 0, 0, 0.22f));
            Box(new Rect(0, Mathf.Repeat(t * 70f, h + 80) - 80, w, 80), new Color(1f, 1f, 1f, 0.035f));
            for (int i = 0; i < 10; i++)
            {
                float a = 0.07f * (10 - i) / 10f, e = i * 14f;
                Box(new Rect(0, 0, w, e + 14), new Color(0, 0, 0, a)); Box(new Rect(0, h - e - 14, w, e + 14), new Color(0, 0, 0, a));
                Box(new Rect(0, 0, e + 14, h), new Color(0, 0, 0, a)); Box(new Rect(w - e - 14, 0, e + 14, h), new Color(0, 0, 0, a));
            }
            // corner brackets
            var white = new Color(1f, 1f, 1f, 0.85f);
            float m = 30f, L = 46f, th = 3f;
            Box(new Rect(m, m, L, th), white); Box(new Rect(m, m, th, L), white);
            Box(new Rect(w - m - L, m, L, th), white); Box(new Rect(w - m - th, m, th, L), white);
            Box(new Rect(m, h - m - th, L, th), white); Box(new Rect(m, h - m - L, th, L), white);
            Box(new Rect(w - m - L, h - m - th, L, th), white); Box(new Rect(w - m - th, h - m - L, th, L), white);
            // CAM label + room name, REC, time
            var big = new GUIStyle(sBig) { alignment = TextAnchor.UpperLeft, fontSize = 46, wordWrap = false };
            var mid = new GUIStyle(sMid) { alignment = TextAnchor.UpperLeft, fontSize = 22, wordWrap = false };
            Lbl(new Rect(m + 22, m + 18, 400, 56), "CAM " + (camIdx + 1).ToString("00"), big, white);
            Lbl(new Rect(m + 24, m + 72, 600, 30), c.name.ToUpper(), mid, new Color(1f, 1f, 1f, 0.75f));
            if (Mathf.Repeat(t, 1.2f) < 0.7f) { Box(new Rect(w - m - 150, m + 30, 18, 18), new Color(1f, 0.1f, 0.1f)); }
            Lbl(new Rect(w - m - 124, m + 22, 120, 34), "REC", new GUIStyle(mid) { fontSize = 28 }, white);
            var now = System.DateTime.Now;
            Lbl(new Rect(m + 24, h - m - 64, 500, 30), now.ToString("MM/dd/yyyy") + "   " + now.ToString("hh:mm:ss tt"), mid, new Color(1f, 1f, 1f, 0.8f));
            // battery / power line
            bool office = InOffice();
            float bat = Mathf.Clamp01(player.battery / 100f);
            Lbl(new Rect(m + 24, h - m - 36, 260, 28), office ? "OFFICE POWER" : "BATTERY", new GUIStyle(mid) { fontSize = 18 }, white);
            if (!office)
            {
                for (int i = 0; i < 5; i++)
                    Box(new Rect(m + 140 + i * 22, h - m - 32, 18, 20), bat > i / 5f ? (bat < 0.25f ? new Color(1f, 0.25f, 0.2f) : new Color(0.6f, 1f, 0.6f)) : new Color(1f, 1f, 1f, 0.15f));
            }
            // the cam map, bottom-right
            DrawCamMap(w, h);
            if (camStatic > 0.15f) Lbl(new Rect(0, h * 0.45f, w, 40), "- SIGNAL -", new GUIStyle(sMid) { fontSize = 26, alignment = TextAnchor.MiddleCenter }, new Color(1, 1, 1, 0.8f));
        }

        void DrawCamMap(float w, float h)
        {
            var tex = level.mapTex;
            float mw = Mathf.Min(w * 0.34f, 520f), mh = mw * tex.height / tex.width;
            var r = new Rect(w - mw - 48, h - mh - 48, mw, mh);
            Box(new Rect(r.x - 10, r.y - 34, r.width + 20, r.height + 44), new Color(0f, 0f, 0f, 0.6f));
            Lbl(new Rect(r.x, r.y - 32, r.width, 26), "LIFE CO.  -  CAMERA MAP", new GUIStyle(sSmall) { fontSize = 13, wordWrap = false, fontStyle = FontStyle.Bold }, new Color(1, 1, 1, 0.8f));
            GUI.color = new Color(1f, 1f, 1f, 0.55f); GUI.DrawTexture(r, tex); GUI.color = Color.white;
            float sc = mw / tex.width;
            // MX blips on the map (Omega and Sudden don't show)
            foreach (var kv in camSnap)
            {
                var tt = MX.Tile(kv.Value);
                Color col = MXData.KindColor(kv.Key);
                Box(new Rect(r.x + (tt.x + 0.5f) * sc - 3, r.y + (tt.y + 0.5f) * sc - 3, 6, 6), col);
            }
            var pt = MX.Tile(player.transform.position);
            if (Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.5f) Box(new Rect(r.x + (pt.x + 0.5f) * sc - 3, r.y + (pt.y + 0.5f) * sc - 3, 7, 7), new Color(0.4f, 0.7f, 1f));
            // a button per camera
            var bs = new GUIStyle(sSmall) { fontSize = 10, alignment = TextAnchor.MiddleCenter, wordWrap = false, fontStyle = FontStyle.Bold };
            for (int i = 0; i < secCams.Count; i++)
            {
                var c = secCams[i];
                var br = new Rect(r.x + (c.tile.x + 0.5f) * sc - 19, r.y + (c.tile.y + 0.5f) * sc - 8, 38, 16);
                bool sel = i == camIdx;
                Box(br, sel ? new Color(0.25f, 0.9f, 0.35f, 0.95f) : new Color(0.15f, 0.15f, 0.17f, 0.9f));
                Box(new Rect(br.x, br.y, br.width, 1), new Color(1, 1, 1, 0.5f));
                GUI.color = sel ? Color.black : Color.white;
                GUI.Label(br, "CAM" + (i + 1).ToString("00"), bs);
                GUI.color = Color.white;
                if (PlatformUI.Button(br, GUIContent.none, GUIStyle.none) && i != camIdx) { camIdx = i; FlipCam(); }
            }
            Lbl(new Rect(r.x, r.yMax + 4, r.width, 18), "click a camera  -  A / D to flip  -  release C to close", new GUIStyle(sSmall) { fontSize = 11, wordWrap = false }, new Color(1, 1, 1, 0.6f));
        }
    }
}
