// MX Mortem - generators actually power something you can see: a thick cable runs along the floor from every
// generator to the thing it powers. It's dead and grey until that generator runs, then it glows and pulses toward
// the target, the generator's work light switches on, and the target's beacon turns from red to green.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public partial class Game
    {
        class PowerLine { public string flag, target; public List<Renderer> segs = new List<Renderer>(); public Light work; public Renderer beacon; public Light beaconL; }
        readonly List<PowerLine> powerLines = new List<PowerLine>();
        Material cableOff, cableOn, cablePulse, beaconRed, beaconGreen;

        void BuildPowerLines()
        {
            powerLines.Clear();
            cableOff = MX.Mat(new Color(0.12f, 0.12f, 0.13f), 0.4f);
            cableOn = MX.Mat(new Color(0.2f, 0.85f, 1f), 0.5f, 1.6f);
            cablePulse = MX.Mat(new Color(0.85f, 1f, 1f), 0.5f, 4f);
            beaconRed = MX.Mat(new Color(1f, 0.1f, 0.08f), 0.5f, 2.5f);
            beaconGreen = MX.Mat(new Color(0.15f, 1f, 0.3f), 0.5f, 2.5f);
            foreach (var g in puzzles)
            {
                if (g.type != "generator") continue;
                string myFlag = J.GS(g.d, "flag"), grp = J.GS(g.d, "group");
                // what does it power? the puzzle that needs this generator (or its group)
                Puzzle tgt = null;
                foreach (var q in puzzles)
                {
                    if (q == g) continue;
                    string need = J.GS(q.d, "need");
                    if (need != "" && (need == myFlag || (grp != "" && need == grp))) { tgt = q; break; }
                }
                var pl = new PowerLine { flag = myFlag, target = tgt != null ? tgt.id : "" };
                var root = new GameObject("power_" + g.id).transform;
                root.SetParent(chRoot, false);
                // a work light on the generator
                pl.work = new GameObject("work_light").AddComponent<Light>();
                pl.work.transform.SetParent(root, false);
                pl.work.transform.position = g.go.transform.position + Vector3.up * 3.2f;
                pl.work.type = LightType.Point; pl.work.range = 14f; pl.work.intensity = 0f; pl.work.color = new Color(1f, 0.92f, 0.75f); pl.work.shadows = LightShadows.None;
                if (tgt != null)
                {
                    var path = Pathfinder.Find(g.tile, tgt.tile, 40000);
                    if (path.Count > 0)
                    {
                        Vector3 prev = MX.W(g.tile, 0.06f);
                        int i = 0;
                        foreach (var tp in path)
                        {
                            Vector3 cur = MX.W(tp, 0.06f);
                            // keep the cable against the side of the corridor so it doesn't look like a tripwire
                            Vector3 seg = cur - prev;
                            if (seg.sqrMagnitude > 0.01f)
                            {
                                var c = MX.Prim(PrimitiveType.Cube, root, (prev + cur) * 0.5f, new Vector3(0.16f, 0.08f, seg.magnitude + 0.05f), cableOff);
                                c.transform.rotation = Quaternion.LookRotation(seg);
                                pl.segs.Add(c.GetComponent<Renderer>());
                            }
                            prev = cur; i++;
                        }
                    }
                    // beacon on the powered thing (one per target)
                    bool dup = false; foreach (var o in powerLines) if (o.target == pl.target && o.beacon != null) dup = true;
                    if (dup) { powerLines.Add(pl); continue; }
                    var b = MX.Prim(PrimitiveType.Sphere, root, tgt.go.transform.position + Vector3.up * ((J.Has(tgt.d, "y") ? J.F(tgt.d["y"]) : 0f) + 2.6f), Vector3.one * 0.35f, beaconRed);
                    pl.beacon = b.GetComponent<Renderer>();
                    pl.beaconL = new GameObject("beacon_light").AddComponent<Light>();
                    pl.beaconL.transform.SetParent(b.transform, false);
                    pl.beaconL.type = LightType.Point; pl.beaconL.range = 5f; pl.beaconL.intensity = 1.2f; pl.beaconL.color = Color.red; pl.beaconL.shadows = LightShadows.None;
                }
                powerLines.Add(pl);
            }
        }

        void TickPowerLines(float dt)
        {
            float t = Time.time;
            foreach (var pl in powerLines)
            {
                bool on = Flag(pl.flag);
                if (pl.work != null) pl.work.intensity = Mathf.MoveTowards(pl.work.intensity, on ? 3.5f : 0f, dt * 4f);
                int n = pl.segs.Count;
                for (int i = 0; i < n; i++)
                {
                    if (pl.segs[i] == null) continue;
                    Material m = !on ? cableOff : (Mathf.Repeat(i * 0.35f - t * 6f, 6f) < 1f ? cablePulse : cableOn);
                    if (pl.segs[i].sharedMaterial != m) pl.segs[i].sharedMaterial = m;
                }
                if (pl.beacon != null)
                {
                    // the target goes green when everything it needs is running
                    bool ready = false;
                    foreach (var q in puzzles) if (q.id == pl.target) { string need = J.GS(q.d, "need"); ready = need == "" || Flag(need); }
                    var bm = ready ? beaconGreen : beaconRed;
                    if (pl.beacon.sharedMaterial != bm) { pl.beacon.sharedMaterial = bm; pl.beaconL.color = ready ? Color.green : Color.red; }
                }
            }
        }
    }
}
