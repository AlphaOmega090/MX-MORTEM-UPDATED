// MX Mortem - "make it GRAND": the Theater pass. Builds on Grand.Theater (stage, curtains, seats, chandeliers):
// a balcony across the back with tiered seats, upper side galleries, tall panelled walls, a gold coffered ceiling
// with warm cove light, a giant central chandelier, a sunburst crest and bulb marquee over the stage, light beams
// from the stage spots (on with the Theater generator) and a chasing-bulb marquee outside the entrance.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public static class GrandUp
    {
        static readonly List<Material> shaftMats = new List<Material>();
        static readonly List<float> shaftAlpha = new List<float>();
        static Material chaseA, chaseB;
        static Transform stageCurtain;
        static Light stageGlow;
        static float chaseT;
        static Mesh cone;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { shaftMats.Clear(); shaftAlpha.Clear(); chaseA = chaseB = null; cone = null; carriers.Clear(); pistons.Clear(); stageCurtain = null; stageGlow = null; }

        static Material gold, goldDim, velvet, velvetDk, woodDk, black, cream, warmGlow, bulbM;
        static void Mats()
        {
            gold = MX.Mat(new Color(0.95f, 0.72f, 0.25f), 0.75f, 0.12f, 0.75f);
            goldDim = MX.Mat(new Color(0.55f, 0.4f, 0.15f), 0.6f, 0f, 0.7f);
            velvet = MX.Mat(new Color(0.55f, 0.03f, 0.08f), 0.25f);
            velvetDk = MX.Mat(new Color(0.32f, 0.02f, 0.05f), 0.2f);
            woodDk = MX.Mat(new Color(0.22f, 0.12f, 0.07f), 0.5f);
            black = MX.Mat(new Color(0.05f, 0.05f, 0.06f), 0.4f);
            cream = MX.Mat(new Color(0.85f, 0.78f, 0.62f), 0.35f);
            warmGlow = MX.Mat(new Color(1f, 0.72f, 0.38f), 0.3f, 2.6f);
            bulbM = MX.Mat(new Color(1f, 0.86f, 0.55f), 0.5f, 3.2f);
        }

        static GameObject Box(Transform p, Vector3 pos, Vector3 size, Material m) { return MX.Prim(PrimitiveType.Cube, p, pos, size, m); }
        static GameObject Cyl(Transform p, Vector3 pos, Vector3 size, Material m) { return MX.Prim(PrimitiveType.Cylinder, p, pos, size, m); }
        static GameObject Ball(Transform p, Vector3 pos, Vector3 size, Material m) { return MX.Prim(PrimitiveType.Sphere, p, pos, size, m); }

        static Light Point(Transform p, Vector3 pos, Color c, float range, float intensity)
        {
            var l = new GameObject("grand_light").AddComponent<Light>();
            l.transform.SetParent(p, false); l.transform.position = pos;
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            return l;
        }

        public static void Theater(Level lv, Transform root)
        {
            var r = MX.Area("theater");
            if (r.width == 0) return;
            Mats();
            var th = new GameObject("GrandTheaterUp").transform; th.SetParent(root, false);
            float H = lv.Ceil(new Vector2Int(60, 42));
            const float xW = 106f, xStage = 144f, xE = 156f, zN = -72f, zS = -100f, zc = -86f;
            float depth = zN - zS;

            // ---------------- the balcony across the back (west) wall, over the entrance
            const float BY = 5.8f, BX1 = 113.2f;   // balcony floor height, front edge
            Box(th, new Vector3((xW + BX1) * 0.5f, BY, zc), new Vector3(BX1 - xW, 0.4f, depth), woodDk);
            Box(th, new Vector3(BX1, BY - 0.45f, zc), new Vector3(0.18f, 1.3f, depth), velvetDk);           // fascia
            Box(th, new Vector3(BX1 + 0.05f, BY + 0.18f, zc), new Vector3(0.12f, 0.12f, depth), gold);
            Box(th, new Vector3(BX1 + 0.05f, BY - 1.1f, zc), new Vector3(0.12f, 0.12f, depth), gold);
            for (int i = 0; i < 22; i++)
                Ball(th, new Vector3(BX1 + 0.14f, BY - 0.45f, zN - 0.7f - i * (depth - 1.4f) / 21f), Vector3.one * 0.16f, bulbM);
            // brass railing
            Box(th, new Vector3(BX1 - 0.1f, BY + 1.15f, zc), new Vector3(0.09f, 0.09f, depth), gold);
            for (int i = 0; i <= 20; i++)
                Cyl(th, new Vector3(BX1 - 0.1f, BY + 0.65f, zN - i * depth / 20f), new Vector3(0.05f, 0.5f, 0.05f), gold);
            // columns holding it up
            for (int i = 0; i < 5; i++)
            {
                float z = zN - 3f - i * (depth - 6f) / 4f;
                if (z < -83.5f && z > -88.5f) continue;   // the doorway under the balcony stays clear
                Cyl(th, new Vector3(BX1 - 0.4f, BY * 0.5f, z), new Vector3(0.55f, BY * 0.5f, 0.55f), cream);
                Cyl(th, new Vector3(BX1 - 0.4f, BY - 0.35f, z), new Vector3(0.8f, 0.12f, 0.8f), gold);
                Cyl(th, new Vector3(BX1 - 0.4f, 0.12f, z), new Vector3(0.8f, 0.12f, 0.8f), gold);
            }
            // three tiers of seats stepping up toward the back wall, facing the stage
            for (int row = 0; row < 3; row++)
            {
                float sx = BX1 - 1.3f - row * 1.9f, sy = BY + 0.2f + row * 0.55f;
                Box(th, new Vector3(sx - 0.2f, sy - 0.25f, zc), new Vector3(1.9f, 0.5f + row * 0.0f, depth), woodDk);   // the step
                for (int i = 0; i < 24; i++)
                {
                    float z = zN - 1.0f - i * (depth - 2f) / 23f;
                    Box(th, new Vector3(sx, sy + 0.25f, z), new Vector3(0.6f, 0.14f, 0.85f), velvet);
                    Box(th, new Vector3(sx - 0.35f, sy + 0.6f, z), new Vector3(0.14f, 0.85f, 0.85f), velvet);
                }
            }

            // ---------------- upper side galleries (north and south walls)
            foreach (bool north in new[] { true, false })
            {
                float wz = north ? zN : zS, dz = north ? -1f : 1f;
                const float GY = 9.2f, GD = 1.6f;
                float gx0 = BX1 + 0.5f, gx1 = xStage - 2.5f, gl = gx1 - gx0, gxc = (gx0 + gx1) * 0.5f;
                Box(th, new Vector3(gxc, GY, wz + dz * GD * 0.5f), new Vector3(gl, 0.3f, GD), woodDk);
                Box(th, new Vector3(gxc, GY - 0.45f, wz + dz * GD), new Vector3(gl, 0.9f, 0.14f), velvetDk);
                Box(th, new Vector3(gxc, GY + 0.15f, wz + dz * GD), new Vector3(gl, 0.1f, 0.18f), gold);
                Box(th, new Vector3(gxc, GY - 0.92f, wz + dz * GD), new Vector3(gl, 0.08f, 0.16f), gold);
                Box(th, new Vector3(gxc, GY + 1.1f, wz + dz * (GD - 0.05f)), new Vector3(gl, 0.08f, 0.08f), gold);
                for (float x = gx0; x <= gx1 + 0.01f; x += 1.5f) Cyl(th, new Vector3(x, GY + 0.6f, wz + dz * (GD - 0.05f)), new Vector3(0.04f, 0.5f, 0.04f), gold);
                for (float x = gx0 + 1f; x < gx1; x += 4f)
                {
                    // corbels under the gallery and a lamp on each one
                    Box(th, new Vector3(x, GY - 1.2f, wz + dz * 0.45f), new Vector3(0.35f, 1.4f, 0.9f), cream);
                    Ball(th, new Vector3(x, GY - 1.35f, wz + dz * 1.15f), new Vector3(0.28f, 0.36f, 0.28f), warmGlow);
                }
            }

            // ---------------- tall panelled upper walls and pilasters
            foreach (bool north in new[] { true, false })
            {
                float wz = north ? zN - 0.07f : zS + 0.07f;
                for (float x = 116f; x < xStage - 2f; x += 4f)
                {
                    Box(th, new Vector3(x, (10.6f + H - 1.2f) * 0.5f, wz), new Vector3(2.7f, H - 1.2f - 10.6f, 0.06f), velvetDk);
                    Box(th, new Vector3(x, H - 1.15f, wz), new Vector3(2.9f, 0.1f, 0.1f), gold);
                    Box(th, new Vector3(x, 10.6f, wz), new Vector3(2.9f, 0.1f, 0.1f), gold);
                    var med = Cyl(th, new Vector3(x, (10.6f + H - 1.2f) * 0.5f, wz + (north ? -0.05f : 0.05f)), new Vector3(0.9f, 0.03f, 0.9f), gold);
                    med.transform.localRotation = Quaternion.Euler(90, 0, 0);
                }
            }
            // back wall (behind the balcony) above it: panels and a big clock-face medallion
            for (float z = zN - 3f; z > zS + 2f; z -= 4f)
                Box(th, new Vector3(xW + 0.07f, (BY + 2.6f + H - 1.2f) * 0.5f, z), new Vector3(0.06f, H - 1.2f - BY - 2.6f, 2.7f), velvetDk);

            // ---------------- gold coffered ceiling with cove light round the edge
            for (float x = xW + 4f; x < xE; x += 5f) Box(th, new Vector3(x, H - 0.35f, zc), new Vector3(0.45f, 0.7f, depth), goldDim);
            for (float z = zN - 4f; z > zS; z -= 5f) Box(th, new Vector3((xW + xE) * 0.5f, H - 0.35f, z), new Vector3(xE - xW, 0.7f, 0.45f), goldDim);
            foreach (float z in new[] { zN - 0.3f, zS + 0.3f }) Box(th, new Vector3((xW + xStage) * 0.5f, H - 0.9f, z), new Vector3(xStage - xW, 0.12f, 0.3f), warmGlow);
            // ceiling rose round the big chandelier
            Cyl(th, new Vector3(126f, H - 0.15f, zc), new Vector3(7.5f, 0.12f, 7.5f), gold);
            Cyl(th, new Vector3(126f, H - 0.25f, zc), new Vector3(5.8f, 0.12f, 5.8f), velvetDk);
            Cyl(th, new Vector3(126f, H - 0.32f, zc), new Vector3(4.4f, 0.08f, 4.4f), goldDim);

            // ---------------- the giant central chandelier
            {
                float cy = H - 5.2f;
                var ch = new GameObject("grand_chandelier").transform; ch.SetParent(th, false); ch.position = new Vector3(126f, cy, zc);
                Cyl(ch, new Vector3(0, (H - cy) * 0.5f, 0), new Vector3(0.08f, (H - cy) * 0.5f, 0.08f), gold);
                var cry = MX.Mat(new Color(1f, 0.95f, 0.85f), 0.95f, 1.8f);
                float[] ringR = { 2.6f, 1.9f, 1.2f, 0.6f };
                float[] ringY = { 0f, -0.8f, -1.5f, -2.1f };
                for (int k = 0; k < ringR.Length; k++)
                {
                    Cyl(ch, new Vector3(0, ringY[k], 0), new Vector3(ringR[k] * 2.1f, 0.06f, ringR[k] * 2.1f), gold);
                    int n = 10 + k * -2 + 10;
                    for (int i = 0; i < n; i++)
                    {
                        float a = i / (float)n * Mathf.PI * 2f + k * 0.3f;
                        Ball(ch, new Vector3(Mathf.Cos(a) * ringR[k], ringY[k] - 0.35f, Mathf.Sin(a) * ringR[k]), new Vector3(0.14f, 0.45f, 0.14f), cry);
                        if (k == 0 && i % 2 == 0) Ball(ch, new Vector3(Mathf.Cos(a) * ringR[k], ringY[k] + 0.25f, Mathf.Sin(a) * ringR[k]), new Vector3(0.14f, 0.2f, 0.14f), bulbM);
                    }
                }
                Ball(ch, new Vector3(0, -2.7f, 0), new Vector3(0.5f, 0.8f, 0.5f), cry);
                Point(ch, new Vector3(126f, cy - 1.2f, zc), new Color(1f, 0.82f, 0.55f), 30f, 3.2f);
            }
            // fill light so the whole room reads: warm wall-wash from the galleries
            foreach (float x in new[] { 118f, 134f })
                foreach (float z in new[] { zN - 2.5f, zS + 2.5f })
                    Point(th, new Vector3(x, 8.2f, z), new Color(1f, 0.7f, 0.45f), 16f, 1.6f);

            // ---------------- over the stage: sunburst crest and a bulb-bordered marquee
            {
                var cr = new GameObject("stage_crest").transform; cr.SetParent(th, false);
                cr.position = new Vector3(xStage - 0.35f, H - 3.4f, zc); cr.rotation = Quaternion.Euler(0, 90f, 0);
                var disc = Cyl(cr, Vector3.zero, new Vector3(3.4f, 0.08f, 3.4f), gold); disc.transform.localRotation = Quaternion.Euler(90, 0, 0);
                var disc2 = Cyl(cr, new Vector3(0, 0, -0.05f), new Vector3(2.6f, 0.06f, 2.6f), velvetDk); disc2.transform.localRotation = Quaternion.Euler(90, 0, 0);
                for (int i = 0; i < 13; i++)
                {
                    float a = Mathf.Lerp(-80f, 80f, i / 12f);
                    var ray = Box(cr, Vector3.zero, new Vector3(0.22f, 3.6f, 0.06f), gold);
                    ray.transform.localRotation = Quaternion.Euler(0, 0, a);
                    ray.transform.localPosition = Quaternion.Euler(0, 0, a) * new Vector3(0, 2.9f, 0.04f);
                }
                MX.Text(cr, new Vector3(0, 0.15f, -0.1f), "LIFE\nCO.", new Color(1f, 0.82f, 0.35f), 0.08f, 96);

                var mq = new GameObject("grand_marquee").transform; mq.SetParent(th, false);
                float my = H - 7.0f;
                mq.position = new Vector3(xStage - 0.4f, my, zc); mq.rotation = Quaternion.Euler(0, 90f, 0);
                Box(mq, Vector3.zero, new Vector3(15f, 2.4f, 0.12f), black);
                Box(mq, new Vector3(0, 0, 0.05f), new Vector3(15.4f, 2.8f, 0.06f), gold);
                MX.Text(mq, new Vector3(0, 0.05f, -0.1f), "THE  MX  SHOW", new Color(1f, 0.8f, 0.3f), 0.16f, 128);
                var bl = new List<Vector3>();
                for (int i = 0; i <= 30; i++) { float x = Mathf.Lerp(-7.5f, 7.5f, i / 30f); bl.Add(new Vector3(x, 1.25f, -0.1f)); bl.Add(new Vector3(x, -1.25f, -0.1f)); }
                for (int i = 1; i < 5; i++) { float y = Mathf.Lerp(-1.25f, 1.25f, i / 5f); bl.Add(new Vector3(-7.5f, y, -0.1f)); bl.Add(new Vector3(7.5f, y, -0.1f)); }
                ChaseBulbs(mq, bl, 0.17f);
            }

            // ---------------- the stage curtain: flown out by the CURTAIN RIG lever (flag curtain_up).
            // SESSION QF10: it used to hang across the whole proscenium and turned the stage into a red
            // wall. It is the one curtain the puzzle needs, so it stays, but it now hangs against the
            // stage's back wall, out of the walking space, and the stage opening is clear.
            {
                stageCurtain = new GameObject("stage_curtain").transform; stageCurtain.SetParent(th, false);
                stageCurtain.position = new Vector3(xE - 1.0f, 5.4f, zc);
                Box(stageCurtain, new Vector3(0, -2.1f, 0), new Vector3(0.2f, 4.2f, depth - 1.2f), velvet);
                for (int i = 0; i < 22; i++) Box(stageCurtain, new Vector3(-0.12f, -2.1f, -depth * 0.5f + 1.2f + i * (depth - 2.4f) / 21f), new Vector3(0.12f, 4.2f, 0.25f), velvetDk);
                Box(stageCurtain, new Vector3(-0.14f, -4.15f, 0), new Vector3(0.1f, 0.12f, depth - 1.2f), gold);
            }

            // ---------------- MEMORY MATCH: the board hangs behind this curtain, so the front of the
            // stage says what is back there, and a warm glow leaks out under the velvet while it is down
            {
                var sg = new GameObject("stage_board_sign").transform; sg.SetParent(th, false);
                sg.position = new Vector3(xStage - 0.60f, 6.15f, zc);
                sg.rotation = Quaternion.Euler(0, 90f, 0);      // faces the seats
                Box(sg, Vector3.zero, new Vector3(9.2f, 1.35f, 0.14f), gold);
                Box(sg, new Vector3(0f, 0f, 0.06f), new Vector3(8.9f, 1.12f, 0.06f), MX.Mat(new Color(0.62f, 0.05f, 0.10f), 0.55f));
                MX.Text(sg, new Vector3(0f, 0.19f, -0.10f), "MEMORY MATCH", new Color(1f, 0.93f, 0.55f), 0.095f, 128);
                MX.Text(sg, new Vector3(0f, -0.30f, -0.10f), "- TONIGHT'S SHOW -", new Color(1f, 0.72f, 0.82f), 0.058f, 128);
                var sb = new List<Vector3>();
                for (int i = 0; i <= 20; i++) { float u = Mathf.Lerp(-4.4f, 4.4f, i / 20f); sb.Add(new Vector3(u, 0.60f, -0.12f)); sb.Add(new Vector3(u, -0.60f, -0.12f)); }
                ChaseBulbs(sg, sb, 0.12f);
                // its own little warm wash, so it is legible from the back of the house with the lamps down
                Point(sg, new Vector3(xStage - 1.53f, 6.15f, zc), new Color(1f, 0.86f, 0.6f), 7f, 1.5f);
                // the glow under the curtain: a lit hem strip plus a soft warm light on the apron
                Box(th, new Vector3(xStage + 0.86f, 1.14f, zc), new Vector3(0.05f, 0.10f, depth - 1.6f), warmGlow);
                stageGlow = Point(th, new Vector3(xStage - 0.10f, 0.55f, zc), new Color(1f, 0.78f, 0.5f), 9f, 1.7f);
            }

            // ---------------- light beams from the stage spotlights (on with the generator)
            foreach (var l in Grand.stageLights)
            {
                if (l == null) continue;
                Vector3 p = l.transform.position, f = l.transform.forward;
                float len = 30f;
                if (Physics.Raycast(p + f * 0.5f, f, out var hit, 60f)) len = hit.distance + 0.5f;
                float rad = Mathf.Tan(l.spotAngle * 0.5f * Mathf.Deg2Rad) * len;
                Shaft(th, p, f, len, rad * 0.8f, l.color, 0.028f);   // faint outer haze
                Shaft(th, p, f, len, rad * 0.45f, l.color, 0.035f);  // brighter core: together they fall off softly
            }

            // ---------------- the entrance marquee outside the west doorway
            {
                var ent = new GameObject("theater_entrance").transform; ent.SetParent(th, false);
                ent.position = new Vector3(xW - 2.25f, 4.4f, zc);   // on the corridor face of the west wall
                ent.rotation = Quaternion.Euler(0, 90f, 0);   // parallel to the wall; the readable side (-Z) faces west, out into the corridor
                Box(ent, Vector3.zero, new Vector3(7.5f, 1.8f, 0.2f), black);
                Box(ent, new Vector3(0, 0, 0.06f), new Vector3(7.9f, 2.2f, 0.08f), velvet);
                MX.Text(ent, new Vector3(0, 0.05f, -0.12f), "THEATER", new Color(1f, 0.85f, 0.4f), 0.13f, 128);
                var bl = new List<Vector3>();
                for (int i = 0; i <= 18; i++) { float x = Mathf.Lerp(-3.8f, 3.8f, i / 18f); bl.Add(new Vector3(x, 1.0f, -0.14f)); bl.Add(new Vector3(x, -1.0f, -0.14f)); }
                ChaseBulbs(ent, bl, 0.15f);
                // canopy over the doors
                Box(ent, new Vector3(0, -1.5f, -1.4f), new Vector3(7.9f, 0.25f, 2.8f), velvetDk);
                Box(ent, new Vector3(0, -1.66f, -2.8f), new Vector3(7.9f, 0.1f, 0.1f), gold);
                Point(ent, ent.position + ent.rotation * new Vector3(0, -2.2f, -2.5f), new Color(1f, 0.75f, 0.45f), 9f, 1.8f);
                ent.localScale = Vector3.one * 0.45f;   // it filled the whole corridor wall
            }
        }

        // bulbs that chase: alternate ones share one of two materials, swapped every few frames
        internal static void ChaseBulbs(Transform p, List<Vector3> pos, float size)
        {
            if (chaseA == null)
            {
                chaseA = new Material(MX.Mat(new Color(1f, 0.85f, 0.5f), 0.5f, 3.4f));
                chaseB = new Material(MX.Mat(new Color(1f, 0.85f, 0.5f), 0.5f, 3.4f));
            }
            for (int i = 0; i < pos.Count; i++) Ball(p, pos[i], Vector3.one * size, (i / 2) % 2 == 0 ? chaseA : chaseB);
        }

        public static void Tick(bool stageOn, float dt)
        {
            if (chaseA != null)
            {
                chaseT += dt;
                bool ph = Mathf.FloorToInt(chaseT * 3f) % 2 == 0;
                var on = new Color(1f, 0.85f, 0.5f) * 3.4f; var off = new Color(1f, 0.85f, 0.5f) * 0.35f;
                chaseA.SetColor("_EmissionColor", ph ? on : off);
                chaseB.SetColor("_EmissionColor", ph ? off : on);
            }
            TickFactory(dt);
            if (stageCurtain != null)
            {
                bool up = Game.I != null && Game.I.Flag("curtain_up");
                var ls = stageCurtain.localScale; ls.y = Mathf.MoveTowards(ls.y, up ? 0.04f : 1f, dt * 0.45f); stageCurtain.localScale = ls;
                if (stageGlow != null) stageGlow.intensity = Mathf.MoveTowards(stageGlow.intensity, up ? 0.35f : 1.7f, dt * 1.2f);
            }
            float k = 0f;
            foreach (var l in Grand.stageLights) if (l != null) { k = l.intensity / 14f; break; }
            for (int i = 0; i < shaftMats.Count; i++)
            {
                var c = shaftMats[i].GetColor("_BaseColor"); c.a = shaftAlpha[i] * k;
                shaftMats[i].SetColor("_BaseColor", c);
            }
        }

        // ---------------- a soft additive cone of light: bright at the lamp, fading toward the far end
        static void Shaft(Transform p, Vector3 from, Vector3 dir, float len, float radius, Color c, float alpha, bool always = false)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) return;
            var m = new Material(sh);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            m.SetInt("_ZWrite", 0); m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3050;
            m.SetTexture("_BaseMap", ShaftTex());
            var cc = new Color(c.r, c.g, c.b, always ? alpha : 0f);
            m.SetColor("_BaseColor", cc);
            if (!always) { shaftMats.Add(m); shaftAlpha.Add(alpha); }
            var g = new GameObject("light_shaft", typeof(MeshFilter), typeof(MeshRenderer));
            g.transform.SetParent(p, false);
            g.transform.position = from; g.transform.rotation = Quaternion.LookRotation(dir);
            g.transform.localScale = new Vector3(radius, radius, len);
            g.GetComponent<MeshFilter>().sharedMesh = Cone();
            var rr = g.GetComponent<MeshRenderer>(); rr.sharedMaterial = m;
            rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rr.receiveShadows = false;
        }

        static Texture2D shaftTex;
        static Texture2D ShaftTex()
        {
            if (shaftTex != null) return shaftTex;
            shaftTex = new Texture2D(4, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
            {
                float v = y / 63f, a = Mathf.Pow(1f - v, 1.6f) * Mathf.SmoothStep(0f, 1f, v * 8f);
                for (int x = 0; x < 4; x++) shaftTex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            shaftTex.Apply();
            return shaftTex;
        }

        static Mesh Cone()
        {
            if (cone != null) return cone;
            const int N = 28;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= N; i++)
            {
                float a = i / (float)N * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                v.Add(d * 0.06f); uv.Add(new Vector2(i / (float)N, 0f));
                v.Add(d * 1f + Vector3.forward); uv.Add(new Vector2(i / (float)N, 1f));
            }
            for (int i = 0; i < N; i++) { int a = i * 2; t.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 }); }
            cone = new Mesh { name = "LightShaft" };
            cone.SetVertices(v); cone.SetUVs(0, uv); cone.SetTriangles(t, 0); cone.RecalculateBounds();
            return cone;
        }

        // ================================================================ Production + the MX Lobby
        static readonly List<Transform> carriers = new List<Transform>();
        static readonly List<Transform> pistons = new List<Transform>();
        static float loopX0, loopX1, loopZ0, loopZ1, loopY, loopS, pistT;

        public static void Production(Level lv, Transform root)
        {
            var r = MX.Area("production");
            if (r.width == 0) return;
            Mats();
            var pr = new GameObject("GrandProduction").transform; pr.SetParent(root, false);
            float H = lv.Ceil(new Vector2Int(39, 25));
            const float xW = 44f, xE = 116f, zN = -34f, zS = -66f, xc = 80f, zc = -50f;
            var steel = MX.Mat(new Color(0.3f, 0.32f, 0.35f), 0.5f, 0f, 0.85f);
            var yellow = MX.Mat(new Color(0.85f, 0.7f, 0.1f), 0.5f, 0f, 0.4f);
            var cyanNeon = MX.Mat(new Color(0.35f, 0.9f, 1f), 0.5f, 3.5f);
            var pinkNeon = MX.Mat(new Color(1f, 0.3f, 0.75f), 0.5f, 3.2f);

            // ---------------- roof trusses spanning the hall
            for (float x = xW + 6f; x < xE - 2f; x += 9f)
            {
                float top = H - 0.3f, bot = H - 1.7f, span = zN - zS;
                Box(pr, new Vector3(x, top, zc), new Vector3(0.3f, 0.3f, span), steel);
                Box(pr, new Vector3(x, bot, zc), new Vector3(0.3f, 0.3f, span), steel);
                int n = 10;
                for (int i = 0; i < n; i++)
                {
                    float za = zN - i * span / n, zb = zN - (i + 1) * span / n;
                    var d = Box(pr, new Vector3(x, (top + bot) * 0.5f, (za + zb) * 0.5f), new Vector3(0.14f, 0.14f, Mathf.Sqrt((top - bot) * (top - bot) + (za - zb) * (za - zb))), steel);
                    d.transform.localRotation = Quaternion.Euler((i % 2 == 0 ? 1f : -1f) * Mathf.Atan2(top - bot, za - zb) * Mathf.Rad2Deg, 0, 0);
                }
            }

            // ---------------- the overhead parts loop: hooks carry MX parts round the hall
            loopX0 = xW + 8f; loopX1 = xE - 8f; loopZ0 = zN - 5f; loopZ1 = zS + 5f; loopY = H - 3.0f;
            float lw = loopX1 - loopX0, ld = loopZ0 - loopZ1;
            Box(pr, new Vector3(xc, loopY, loopZ0), new Vector3(lw, 0.35f, 0.25f), yellow);
            Box(pr, new Vector3(xc, loopY, loopZ1), new Vector3(lw, 0.35f, 0.25f), yellow);
            Box(pr, new Vector3(loopX0, loopY, zc), new Vector3(0.25f, 0.35f, ld), yellow);
            Box(pr, new Vector3(loopX1, loopY, zc), new Vector3(0.25f, 0.35f, ld), yellow);
            for (float x = loopX0; x <= loopX1 + 0.1f; x += 9f)
                foreach (float z in new[] { loopZ0, loopZ1 }) Box(pr, new Vector3(x, (loopY + H) * 0.5f, z), new Vector3(0.12f, H - loopY, 0.12f), steel);
            string[] kinds = { "omega", "kabob", "aagar", "snicker", "exceller", "teacher", "x", "tick", "hush", "echo" };
            int nc = 18;
            for (int i = 0; i < nc; i++)
            {
                var cr = new GameObject("carrier").transform; cr.SetParent(pr, false);
                Box(cr, new Vector3(0, -0.6f, 0), new Vector3(0.06f, 1.2f, 0.06f), steel);
                var col = MXData.KindColor(kinds[i % kinds.Length]);
                var body = MX.Mat(col * 0.85f, 0.35f);
                switch (i % 3)
                {
                    case 0:   // a torso shell
                        Box(cr, new Vector3(0, -1.75f, 0), new Vector3(0.9f, 1.2f, 0.55f), body);
                        Box(cr, new Vector3(0, -1.25f, 0), new Vector3(1.3f, 0.25f, 0.55f), body);
                        break;
                    case 1:   // a TV head with a dark screen
                        Box(cr, new Vector3(0, -1.6f, 0), new Vector3(0.95f, 0.75f, 0.75f), body);
                        Box(cr, new Vector3(0, -1.6f, 0.39f), new Vector3(0.75f, 0.55f, 0.02f), black);
                        break;
                    default:  // a pair of long arms
                        Cyl(cr, new Vector3(-0.2f, -2.0f, 0), new Vector3(0.18f, 0.85f, 0.18f), body);
                        Cyl(cr, new Vector3(0.2f, -2.0f, 0), new Vector3(0.18f, 0.85f, 0.18f), body);
                        Ball(cr, new Vector3(-0.2f, -2.9f, 0), Vector3.one * 0.3f, body);
                        Ball(cr, new Vector3(0.2f, -2.9f, 0), Vector3.one * 0.3f, body);
                        break;
                }
                carriers.Add(cr);
            }
            loopS = 0f; PlaceCarriers();

            // ---------------- giant neon LIFE CO. sign on the north wall
            {
                var sg = new GameObject("lifeco_sign").transform; sg.SetParent(pr, false);
                sg.position = new Vector3(xc, H - 3.3f, zN - 0.25f); sg.rotation = Quaternion.Euler(0, 180f, 0);   // faces south, into the hall
                Box(sg, Vector3.zero, new Vector3(20f, 4.2f, 0.25f), black);
                foreach (var y in new[] { 2.0f, -2.0f }) Box(sg, new Vector3(0, y, -0.15f), new Vector3(19.6f, 0.12f, 0.08f), cyanNeon);
                foreach (var x in new[] { 9.75f, -9.75f }) Box(sg, new Vector3(x, 0, -0.15f), new Vector3(0.12f, 4.0f, 0.08f), cyanNeon);
                MX.Text(sg, new Vector3(0, 0.45f, -0.2f), "LIFE CO.", new Color(0.45f, 0.95f, 1f), 0.36f, 160);
                MX.Text(sg, new Vector3(0, -1.3f, -0.2f), "WHERE  MX  COME  ALIVE", new Color(1f, 0.45f, 0.85f), 0.1f, 96);
                Point(pr, sg.position + new Vector3(0, -1f, -3f), new Color(0.4f, 0.85f, 1f), 18f, 2.2f);
            }
            // a giant mural sign on the south wall
            {
                var sg = new GameObject("mx_mural").transform; sg.SetParent(pr, false);
                sg.position = new Vector3(xc, H - 4.6f, zS + 0.25f); sg.rotation = Quaternion.identity;   // faces north
                Box(sg, Vector3.zero, new Vector3(16f, 3.4f, 0.25f), MX.Mat(new Color(0.2f, 0.05f, 0.3f), 0.3f));
                foreach (var y in new[] { 1.6f, -1.6f }) Box(sg, new Vector3(0, y, -0.15f), new Vector3(15.7f, 0.1f, 0.08f), pinkNeon);
                MX.Text(sg, new Vector3(0, 0.2f, -0.2f), "MX  PRODUCTION  LINE", new Color(1f, 0.85f, 0.4f), 0.18f, 128);
                MX.Text(sg, new Vector3(0, -0.9f, -0.2f), "SAFETY FIRST  -  SMILES ALWAYS", new Color(0.5f, 0.95f, 1f), 0.07f, 96);
            }

            // ---------------- high cyan windows with beams falling into the hall
            foreach (bool north in new[] { true, false })
            {
                float wz = north ? zN - 0.12f : zS + 0.12f, into = north ? -1f : 1f;
                for (float x = xW + 6f; x < xE - 4f; x += 9f)
                {
                    if (Mathf.Abs(x - xc) < 11f) continue;   // the signs sit there
                    Box(pr, new Vector3(x, H - 3.6f, wz), new Vector3(4.2f, 3.4f, 0.08f), MX.Mat(new Color(0.3f, 0.75f, 0.95f), 0.6f, 1.6f));
                    Box(pr, new Vector3(x, H - 3.6f, wz + into * 0.06f), new Vector3(0.12f, 3.4f, 0.08f), steel);
                    Box(pr, new Vector3(x, H - 3.6f, wz + into * 0.06f), new Vector3(4.2f, 0.12f, 0.08f), steel);
                    Box(pr, new Vector3(x, H - 1.85f, wz + into * 0.06f), new Vector3(4.5f, 0.2f, 0.12f), steel);
                    Box(pr, new Vector3(x, H - 5.35f, wz + into * 0.06f), new Vector3(4.5f, 0.2f, 0.12f), steel);
                    var dir = new Vector3(0.12f, -0.8f, into * 0.6f).normalized;
                    Shaft(pr, new Vector3(x, H - 3.6f, wz + into * 0.2f), dir, 15f, 2.0f, new Color(0.45f, 0.85f, 1f), 0.012f, true);
                    Shaft(pr, new Vector3(x, H - 3.6f, wz + into * 0.2f), dir, 15f, 1.1f, new Color(0.45f, 0.85f, 1f), 0.014f, true);
                }
            }

            // ---------------- head-press machines on the walls (pistons pump)
            foreach (var mx in new[] { xW + 4.5f, xE - 4.5f })
            {
                foreach (bool north in new[] { true, false })
                {
                    float wz = north ? zN - 0.9f : zS + 0.9f;
                    var m = new GameObject("head_press").transform; m.SetParent(pr, false); m.position = new Vector3(mx, 0f, wz);
                    float b = 5.2f;   // above the catwalk
                    Box(m, new Vector3(0, b + 3.4f, 0), new Vector3(3.2f, 1.2f, 1.6f), steel);
                    Box(m, new Vector3(0, b + 4.2f, 0), new Vector3(2.4f, 0.5f, 1.3f), yellow);
                    Box(m, new Vector3(-1.4f, b + 1.6f, 0), new Vector3(0.3f, 3.4f, 1.2f), steel);
                    Box(m, new Vector3(1.4f, b + 1.6f, 0), new Vector3(0.3f, 3.4f, 1.2f), steel);
                    Box(m, new Vector3(0, b, 0), new Vector3(3.2f, 0.35f, 1.6f), steel);
                    Box(m, new Vector3(0, b + 0.3f, 0), new Vector3(1.0f, 0.3f, 0.9f), MX.Mat(new Color(0.45f, 0.05f, 0.65f), 0.4f));   // a TV head waiting
                    var ps = new GameObject("piston").transform; ps.SetParent(m, false); ps.localPosition = new Vector3(0, b + 2.6f, 0);
                    Cyl(ps, new Vector3(0, 0.3f, 0), new Vector3(0.35f, 0.6f, 0.35f), MX.Mat(new Color(0.8f, 0.82f, 0.85f), 0.9f, 0f, 1f));
                    Box(ps, new Vector3(0, -0.4f, 0), new Vector3(1.4f, 0.3f, 1.1f), steel);
                    Ball(m, new Vector3(1.0f, b + 3.4f, north ? -0.82f : 0.82f), new Vector3(0.18f, 0.18f, 0.05f), MX.Mat(new Color(1f, 0.2f, 0.1f), 0.5f, 3f));
                    pistons.Add(ps);
                    for (int k = 0; k < 3; k++) Cyl(m, new Vector3(-1.1f + k * 1.1f, (b + 4.45f + H) * 0.5f, 0.3f), new Vector3(0.12f, (H - b - 4.45f) * 0.5f, 0.12f), steel);
                }
            }
        }

        public static void LobbyRig(Level lv, Transform root)
        {
            var r = MX.Area("lobby");
            if (r.width == 0) return;
            Mats();
            var lb = new GameObject("GrandLobbyRig").transform; lb.SetParent(root, false);
            float H = lv.Ceil(new Vector2Int(39, 22));
            var steel = MX.Mat(new Color(0.12f, 0.12f, 0.13f), 0.5f, 0f, 0.8f);
            Vector3 c = MX.W(new Vector2(39f, 24.5f));
            float ry = 8.4f, R = 8.5f;
            // a round lighting truss over the display stage, hung from the roof
            int seg = 24;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i / (float)seg * Mathf.PI * 2f, a1 = (i + 1) / (float)seg * Mathf.PI * 2f;
                Vector3 p0 = c + new Vector3(Mathf.Cos(a0) * R, ry, Mathf.Sin(a0) * R), p1 = c + new Vector3(Mathf.Cos(a1) * R, ry, Mathf.Sin(a1) * R);
                foreach (float dy in new[] { 0f, 0.6f })
                {
                    var b = Box(lb, (p0 + p1) * 0.5f + Vector3.up * dy, new Vector3(0.12f, 0.12f, Vector3.Distance(p0, p1) + 0.05f), steel);
                    b.transform.rotation = Quaternion.LookRotation(p1 - p0);
                }
                if (i % 6 == 0) Box(lb, p0 + Vector3.up * (H - ry) * 0.5f, new Vector3(0.05f, H - ry, 0.05f), steel);
                if (i % 2 == 0)
                {
                    // a can light aimed at the stage, with a coloured beam
                    var tgt = c + new Vector3(Mathf.Cos(a0) * 3f, 1.2f, Mathf.Sin(a0) * 3f);
                    var can = Cyl(lb, p0 + Vector3.down * 0.3f, new Vector3(0.35f, 0.25f, 0.35f), steel);
                    can.transform.rotation = Quaternion.LookRotation(tgt - can.transform.position) * Quaternion.Euler(90, 0, 0);
                    Color[] pal = { new Color(1f, 0.35f, 0.8f), new Color(0.35f, 0.85f, 1f), new Color(0.7f, 0.4f, 1f), new Color(1f, 0.8f, 0.4f) };
                    var col = pal[(i / 2) % pal.Length];
                    Shaft(lb, p0 + Vector3.down * 0.4f, (tgt - p0).normalized, Vector3.Distance(p0, tgt), 1.3f, col, 0.03f, true);
                    Ball(lb, p0 + Vector3.down * 0.45f + (tgt - p0).normalized * 0.15f, Vector3.one * 0.22f, MX.Mat(col, 0.5f, 3f));
                }
            }
            // giant 3D "MX" letters hanging over the stage
            var sg = new GameObject("mx_letters").transform; sg.SetParent(lb, false); sg.position = c + new Vector3(0, ry + 2.2f, -2f);
            MX.Text(sg, Vector3.zero, "MX", new Color(1f, 0.82f, 0.3f), 0.28f, 160);
        }

        static void PlaceCarriers()
        {
            float lw = loopX1 - loopX0, ld = loopZ0 - loopZ1, per = 2f * (lw + ld);
            for (int i = 0; i < carriers.Count; i++)
            {
                float s = Mathf.Repeat(loopS + i * per / carriers.Count, per);
                Vector3 p; Vector3 f;
                if (s < lw) { p = new Vector3(loopX0 + s, 0, loopZ0); f = Vector3.right; }
                else if ((s -= lw) < ld) { p = new Vector3(loopX1, 0, loopZ0 - s); f = Vector3.back; }
                else if ((s -= ld) < lw) { p = new Vector3(loopX1 - s, 0, loopZ1); f = Vector3.left; }
                else { s -= lw; p = new Vector3(loopX0, 0, loopZ1 + s); f = Vector3.forward; }
                p.y = loopY - 0.1f;
                carriers[i].position = p; carriers[i].rotation = Quaternion.LookRotation(f);
            }
        }

        static void TickFactory(float dt)
        {
            if (carriers.Count > 0) { loopS += dt * 1.1f; PlaceCarriers(); }
            pistT += dt;
            for (int i = 0; i < pistons.Count; i++)
            {
                var p = pistons[i]; if (p == null) continue;
                float ph = Mathf.Repeat(pistT * 0.4f + i * 0.27f, 1f);
                float down = ph < 0.15f ? Mathf.SmoothStep(0, 1, ph / 0.15f) : ph < 0.3f ? 1f : ph < 0.6f ? 1f - (ph - 0.3f) / 0.3f : 0f;
                var lp = p.localPosition; lp.y = 7.8f - down * 1.6f; p.localPosition = lp;
            }
        }

        // ================================================================ the Entrance: a tall atrium
        public static void Entrance(Level lv, Transform root)
        {
            Mats();
            var en = new GameObject("GrandEntrance").transform; en.SetParent(root, false);
            float H = lv.Ceil(new Vector2Int(39, 55));
            if (H < 9f) return;
            const float xc = 80f, zN = -104f, zS = -118f, zc = -111f;
            var steel = MX.Mat(new Color(0.18f, 0.18f, 0.2f), 0.5f, 0f, 0.8f);
            var purple = MX.Mat(new Color(0.35f, 0.08f, 0.5f), 0.4f);
            var teal = MX.Mat(new Color(0.05f, 0.5f, 0.55f), 0.45f);

            // a big skylight: a night sky through a steel grid, with cold moonlight falling in
            Box(en, new Vector3(xc, H - 0.06f, zc), new Vector3(16f, 0.04f, 9f), MX.Mat(new Color(0.12f, 0.2f, 0.45f), 0.8f, 1.1f));
            for (int i = 0; i <= 8; i++) Box(en, new Vector3(xc - 8f + i * 2f, H - 0.15f, zc), new Vector3(0.14f, 0.2f, 9.1f), steel);
            for (int i = 0; i <= 4; i++) Box(en, new Vector3(xc, H - 0.15f, zc - 4.5f + i * 2.25f), new Vector3(16.1f, 0.2f, 0.14f), steel);
            Shaft(en, new Vector3(xc - 2f, H - 0.2f, zc), new Vector3(0.25f, -1f, 0.15f).normalized, H, 2.3f, new Color(0.55f, 0.7f, 1f), 0.003f, true);
            Shaft(en, new Vector3(xc + 3f, H - 0.2f, zc + 1f), new Vector3(0.25f, -1f, 0.15f).normalized, H, 1.4f, new Color(0.55f, 0.7f, 1f), 0.004f, true);
            Point(en, new Vector3(xc, H - 2f, zc), new Color(0.55f, 0.68f, 1f), 16f, 0.8f);

            // WELCOME TO LIFE CO. over the way into the factory (north)
            {
                var sg = new GameObject("welcome_sign").transform; sg.SetParent(en, false);
                sg.position = new Vector3(xc, H - 3.0f, zN - 0.2f);
                Box(sg, Vector3.zero, new Vector3(17f, 3.0f, 0.2f), purple);
                Box(sg, new Vector3(0, 0, 0.06f), new Vector3(17.5f, 3.4f, 0.1f), gold);
                MX.Text(sg, new Vector3(0, 0.45f, -0.12f), "WELCOME  TO  LIFE CO.", new Color(1f, 0.86f, 0.4f), 0.17f, 128);
                MX.Text(sg, new Vector3(0, -0.75f, -0.12f), "TOYS  THAT  LOVE  YOU  BACK", new Color(0.6f, 0.95f, 1f), 0.08f, 96);
                var bl = new List<Vector3>();
                for (int i = 0; i <= 34; i++) { float x = Mathf.Lerp(-8.6f, 8.6f, i / 34f); bl.Add(new Vector3(x, 1.6f, -0.14f)); bl.Add(new Vector3(x, -1.6f, -0.14f)); }
                ChaseBulbs(sg, bl, 0.16f);
            }

            // a balcony along the south wall, over the exit gate
            {
                const float by = 6.6f; float x0 = 66f, x1 = 94f, d = 2.3f;
                Box(en, new Vector3((x0 + x1) * 0.5f, by, zS + d * 0.5f), new Vector3(x1 - x0, 0.3f, d), woodDk);
                Box(en, new Vector3((x0 + x1) * 0.5f, by - 0.5f, zS + d), new Vector3(x1 - x0, 0.8f, 0.14f), purple);
                Box(en, new Vector3((x0 + x1) * 0.5f, by + 0.15f, zS + d), new Vector3(x1 - x0, 0.1f, 0.18f), gold);
                Box(en, new Vector3((x0 + x1) * 0.5f, by + 1.1f, zS + d - 0.05f), new Vector3(x1 - x0, 0.08f, 0.08f), gold);
                for (float x = x0; x <= x1 + 0.01f; x += 1.4f) Cyl(en, new Vector3(x, by + 0.62f, zS + d - 0.05f), new Vector3(0.05f, 0.47f, 0.05f), gold);
                for (float x = x0 + 1f; x < x1; x += 2.2f) Ball(en, new Vector3(x, by - 0.5f, zS + d + 0.1f), Vector3.one * 0.15f, bulbM);
            }

            // tall MX banners hanging from the roof down both halves of the hall
            string[] who = { "omega", "teacher", "aagar", "kabob", "snicker", "exceller" };
            for (int i = 0; i < who.Length; i++)
            {
                float x = i < 3 ? 67f + i * 3.2f : 87f + (i - 3) * 3.2f;
                var bn = new GameObject("atrium_banner").transform; bn.SetParent(en, false);
                bn.position = new Vector3(x, H - 3.6f, zc - 1f);
                Box(bn, Vector3.zero, new Vector3(1.5f, 5.0f, 0.04f), MX.Mat(MXData.KindColor(who[i]) * 0.9f, 0.2f));
                Box(bn, new Vector3(0, 2.55f, 0), new Vector3(1.7f, 0.12f, 0.12f), gold);
                Box(bn, new Vector3(0, -2.55f, 0), new Vector3(1.7f, 0.1f, 0.1f), gold);
                Box(bn, new Vector3(0, 2.6f + (H - (H - 3.6f + 2.6f)) * 0.5f, 0), new Vector3(0.02f, H - (H - 3.6f + 2.6f), 0.02f), black);
                MX.Text(bn, new Vector3(0, 0.8f, -0.03f), MXData.Name(who[i]).ToUpper().Replace(" ", "\n"), Color.white, 0.05f, 72);
                var b2 = MX.Text(bn, new Vector3(0, 0.8f, 0.03f), MXData.Name(who[i]).ToUpper().Replace(" ", "\n"), Color.white, 0.05f, 72);
                b2.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            }

            // two globe chandeliers on long chains
            foreach (float x in new[] { 70f, 90f })
            {
                float cy = 8.2f;
                var ch = new GameObject("atrium_globe").transform; ch.SetParent(en, false); ch.position = new Vector3(x, cy, zc + 2f);
                Cyl(ch, new Vector3(0, (H - cy) * 0.5f, 0), new Vector3(0.05f, (H - cy) * 0.5f, 0.05f), gold);
                Cyl(ch, new Vector3(0, 0.1f, 0), new Vector3(2.2f, 0.05f, 2.2f), gold);
                var glo = MX.Mat(new Color(1f, 0.95f, 0.85f), 0.6f, 2.2f);
                for (int i = 0; i < 8; i++)
                {
                    float a = i / 8f * Mathf.PI * 2f;
                    Ball(ch, new Vector3(Mathf.Cos(a) * 1.0f, -0.15f, Mathf.Sin(a) * 1.0f), Vector3.one * 0.34f, glo);
                }
                Ball(ch, new Vector3(0, -0.4f, 0), Vector3.one * 0.5f, glo);
                Point(ch, new Vector3(x, cy - 0.8f, zc + 2f), new Color(1f, 0.85f, 0.65f), 14f, 1.6f);
            }
            // teal pilasters with gold caps up the side walls
            foreach (float x in new[] { 64.15f, 95.85f })
                for (float z = zN - 2.5f; z > zS + 1f; z -= 4.5f)
                {
                    Box(en, new Vector3(x, H * 0.5f, z), new Vector3(0.3f, H, 0.9f), teal);
                    Box(en, new Vector3(x, H - 0.5f, z), new Vector3(0.45f, 0.4f, 1.1f), gold);
                }
        }

        // ================================================================ every wing: area supergraphics, colour bands, ducts
        static readonly Dictionary<string, string> WING_NAMES = new Dictionary<string, string> {
            { "plaza", "THE PLAZA" }, { "daycare", "DAYCARE" }, { "genhall", "GENERATOR HALL" }, { "coldstore", "COLD STORAGE" },
            { "greenhouse", "GREENHOUSE" },
            { "classrooms", "CLASSROOMS" }, { "innovation", "INNOVATION" }, { "storage", "STORAGE" }, { "playwing", "PLAY WING" },
            { "express", "LIFE CO. EXPRESS" }, { "powerplant", "POWER PLANT" }, { "depot", "DEPOT" }, { "hookyard", "HOOK YARD" },
            { "kitchen", "KABOB'S KITCHEN" },
        };
        static readonly Dictionary<string, Color> WING_COL = new Dictionary<string, Color> {
            { "plaza", new Color(0.95f, 0.45f, 0.15f) }, { "daycare", new Color(0.95f, 0.35f, 0.6f) }, { "genhall", new Color(0.95f, 0.75f, 0.1f) },
            { "coldstore", new Color(0.35f, 0.75f, 0.95f) }, { "classrooms", new Color(0.3f, 0.75f, 0.35f) }, { "innovation", new Color(0.55f, 0.35f, 0.95f) },
            { "storage", new Color(0.85f, 0.55f, 0.2f) }, { "playwing", new Color(0.2f, 0.6f, 0.95f) }, { "express", new Color(0.9f, 0.2f, 0.25f) },
            { "powerplant", new Color(0.95f, 0.6f, 0.1f) }, { "depot", new Color(0.6f, 0.65f, 0.7f) }, { "hookyard", new Color(0.95f, 0.8f, 0.2f) },
            { "greenhouse", new Color(0.35f, 0.85f, 0.45f) }, { "kitchen", new Color(0.9f, 0.25f, 0.2f) },
        };

        public static void Wings(Level lv, Transform root)
        {
            Mats();
            var wr = new GameObject("GrandWings").transform; wr.SetParent(root, false);
            foreach (var kv in WING_NAMES)
            {
                var r = MX.Area(kv.Key);
                if (r.width == 0) continue;
                var col = WING_COL[kv.Key];
                var band = MX.Mat(col * 0.75f, 0.35f);
                var bandDk = MX.Mat(col * 0.35f, 0.3f);
                var glow = MX.Mat(col, 0.4f, 1.6f);
                // which theme fills this area
                var cnt = new Dictionary<int, int>();
                for (int y = r.yMin; y < r.yMax; y++) for (int x = r.xMin; x < r.xMax; x++)
                    { var t = new Vector2Int(x, y); if (lv.InB(t) && !lv.IsWall(t)) { int th = MXData.Theme[x, y]; cnt[th] = cnt.TryGetValue(th, out var c0) ? c0 + 1 : 1; } }
                int main = -1, best = 0; foreach (var c in cnt) if (c.Value > best) { best = c.Value; main = c.Key; }
                if (main < 0) continue;
                // colour bands round every wall of the wing, and find the longest straight wall for the big name
                var runs = new Dictionary<string, List<Level.WallSlot>>();
                foreach (var s in lv.WallSlots)
                {
                    if (s.theme != main || !r.Contains(s.tile)) continue;
                    float ceil = lv.Ceil(s.tile);
                    var g = new GameObject("band").transform; g.SetParent(wr, false);
                    g.position = s.pos + s.normal * 0.02f; g.rotation = Quaternion.LookRotation(-s.normal);
                    Box(g, new Vector3(0, ceil - 1.4f, 0), new Vector3(MX.S + 0.02f, 0.5f, 0.03f), band);
                    Box(g, new Vector3(0, ceil - 1.05f, 0), new Vector3(MX.S + 0.02f, 0.08f, 0.03f), glow);
                    Box(g, new Vector3(0, 0.55f, 0), new Vector3(MX.S + 0.02f, 1.1f, 0.025f), bandDk);
                    string key = Mathf.RoundToInt(s.normal.x) + "," + Mathf.RoundToInt(s.normal.z) + ":" + (Mathf.Abs(s.normal.x) > 0.5f ? Mathf.RoundToInt(s.pos.x * 2f) : Mathf.RoundToInt(s.pos.z * 2f));
                    if (!runs.TryGetValue(key, out var l)) runs[key] = l = new List<Level.WallSlot>();
                    l.Add(s);
                }
                List<Level.WallSlot> bestRun = null;
                foreach (var l in runs.Values)
                {
                    bool alongX = Mathf.Abs(l[0].normal.z) > 0.5f;
                    l.Sort((a, b) => (alongX ? a.pos.x : a.pos.z).CompareTo(alongX ? b.pos.x : b.pos.z));
                    int st = 0;
                    for (int i = 1; i <= l.Count; i++)
                    {
                        bool brk = i == l.Count || Mathf.Abs((alongX ? l[i].pos.x - l[i - 1].pos.x : l[i].pos.z - l[i - 1].pos.z)) > MX.S + 0.1f;
                        if (!brk) continue;
                        if (bestRun == null || i - st > bestRun.Count) bestRun = l.GetRange(st, i - st);
                        st = i;
                    }
                }
                if (bestRun != null && bestRun.Count >= 5)
                {
                    var a = bestRun[0]; var b = bestRun[bestRun.Count - 1];
                    Vector3 mid = (a.pos + b.pos) * 0.5f;
                    float len = Vector3.Distance(a.pos, b.pos) + MX.S;
                    float ceil = lv.Ceil(a.tile);
                    float w = Mathf.Min(len * 0.8f, 24f), h = Mathf.Clamp(w * 0.16f, 1.6f, 2.8f);
                    var sg = new GameObject("wing_name_" + kv.Key).transform; sg.SetParent(wr, false);
                    sg.position = mid + a.normal * 0.06f + Vector3.up * Mathf.Min(ceil - 2.9f, 4.4f);
                    sg.rotation = Quaternion.LookRotation(-a.normal);
                    Box(sg, Vector3.zero, new Vector3(w, h, 0.06f), bandDk);
                    Box(sg, new Vector3(0, h * 0.5f, -0.02f), new Vector3(w, 0.1f, 0.06f), glow);
                    Box(sg, new Vector3(0, -h * 0.5f, -0.02f), new Vector3(w, 0.1f, 0.06f), glow);
                    MX.Text(sg, new Vector3(0, 0, -0.06f), kv.Value, Color.Lerp(col, Color.white, 0.55f), Mathf.Min(0.2f, w / (kv.Value.Length * 0.9f) * 0.11f), 128);
                    var l = Point(wr, sg.position + a.normal * 2.5f, col, 10f, 1.2f);
                }
                // ducts along the ceiling of the big wings
                if (r.width * r.height >= 300 && !ProductionHall.IsTall(main))
                {
                    bool alongX = r.width >= r.height;
                    for (int k = 1; k <= 2; k++)
                    {
                        float f = k / 3f;
                        Vector3 p0, p1;
                        if (alongX) { float y = r.yMin + r.height * f; p0 = MX.W(new Vector2(r.xMin + 0.5f, y)); p1 = MX.W(new Vector2(r.xMax - 1.5f, y)); }
                        else { float x = r.xMin + r.width * f; p0 = MX.W(new Vector2(x, r.yMin + 0.5f)); p1 = MX.W(new Vector2(x, r.yMax - 1.5f)); }
                        float ch = MX.WALL_H - 0.6f;
                        p0.y = p1.y = ch;
                        if (!Decor.Duct(wr, p0, p1))
                        {
                            var d = Box(wr, (p0 + p1) * 0.5f, new Vector3(alongX ? Vector3.Distance(p0, p1) : 0.9f, 0.6f, alongX ? 0.9f : Vector3.Distance(p0, p1)), MX.Mat(new Color(0.55f, 0.57f, 0.6f), 0.6f, 0f, 0.8f));
                        }
                    }
                }
            }
            StaticBatchingUtility.Combine(wr.gameObject);
        }
    }
}
