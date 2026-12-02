// MX Mortem - the set pieces at the ends of parts:
//   * the service lift (a real cage you step into; the gate slams and it sinks out of the Play Wing)
//   * the cracked ceiling in the last chase (lead Omega under it and drop it on him)
//   * the finale: Allas betrays you, Omega bursts out of a vent and charges, you grapple onto a freight lift with
//     the magnet hands, Omega drags it down, you laser him off, and the lift falls. Black. The end.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public partial class Game
    {
        public float fadeA;              // full-screen black (drawn by GameUI)
        public string finPrompt = "";    // big centre prompt during the finale

        void ResetSetPieces()
        {
            fadeA = 0f; finPrompt = "";
            exitLift = null; liftT = -1f; rideA = rideB = null; rideT = -1f;
            ceil = null;
            fin = null; finPhase = "";
            ending = false; if (eRoot != null) { Destroy(eRoot.gameObject); eRoot = null; }
            if (player != null) { player.lockMove = false; player.noLaser = false; }
        }

        static Vector2Int WallSide(Level lv, Vector2Int t)
        {
            foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                if (lv.IsWall(t + d)) return d;
            return Vector2Int.up;
        }

        // ================================================================ service lifts
        class LiftCage
        {
            public Transform root, gate;
            public Renderer lamp, button;
            public Light light;
            public Vector3 home;
        }
        LiftCage exitLift, rideA, rideB;
        float liftT = -1f, rideT = -1f;
        Vector2Int rideOmega;
        bool rideSlam, rideJump;

        LiftCage BuildLiftCage(Vector2Int tile)
        {
            var wd = WallSide(level, tile);
            Vector3 into = new Vector3(wd.x, 0, -wd.y);
            var L = new LiftCage();
            L.root = new GameObject("ServiceLift").transform;
            L.root.SetParent(chRoot, false);
            L.root.position = MX.W(tile);
            L.root.rotation = Quaternion.LookRotation(-into);     // local +Z: out of the cage, toward the room
            L.home = L.root.position;
            var steel = MX.Mat(new Color(0.32f, 0.33f, 0.36f), 0.55f, 0f, 0.85f);
            var dark = MX.Mat(new Color(0.08f, 0.08f, 0.09f), 0.4f, 0f, 0.6f);
            var yel = MX.Mat(new Color(0.95f, 0.75f, 0.1f), 0.45f);
            var purple = MX.Mat(new Color(0.42f, 0.0f, 0.62f), 0.45f);
            const float hw = 0.95f, top = 3.2f;
            var t = L.root;
            MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.06f, 0), new Vector3(hw * 2f, 0.12f, hw * 2f), MX.Mat(new Color(0.22f, 0.23f, 0.25f), 0.5f, 0f, 0.8f), true);
            for (int i = 0; i < 8; i++)
                foreach (float ez in new[] { hw - 0.06f, -hw + 0.06f })
                    MX.Prim(PrimitiveType.Cube, t, new Vector3(-hw + 0.12f + i * 0.24f, 0.125f, ez), new Vector3(0.12f, 0.01f, 0.1f), i % 2 == 0 ? yel : dark);
            foreach (var c in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) })
                MX.Prim(PrimitiveType.Cube, t, new Vector3(c.x * hw, top * 0.5f, c.y * hw), new Vector3(0.1f, top, 0.1f), steel);
            MX.Prim(PrimitiveType.Cube, t, new Vector3(0, top, 0), new Vector3(hw * 2f + 0.1f, 0.12f, hw * 2f + 0.1f), steel);
            MX.Prim(PrimitiveType.Cylinder, t, new Vector3(0, top + 1.5f, 0), new Vector3(0.06f, 1.5f, 0.06f), dark);   // hoist cable
            for (int i = 1; i < 8; i++)
            {
                float u = -hw + i * hw * 2f / 8f;
                MX.Prim(PrimitiveType.Cylinder, t, new Vector3(u, top * 0.5f, -hw), new Vector3(0.03f, top * 0.5f, 0.03f), steel);
                MX.Prim(PrimitiveType.Cylinder, t, new Vector3(-hw, top * 0.5f, u), new Vector3(0.03f, top * 0.5f, 0.03f), steel);
                MX.Prim(PrimitiveType.Cylinder, t, new Vector3(hw, top * 0.5f, u), new Vector3(0.03f, top * 0.5f, 0.03f), steel);
            }
            foreach (float y in new[] { 1.1f, 2.2f })
                foreach (var s in new[] { new Vector3(0, y, -hw), new Vector3(-hw, y, 0), new Vector3(hw, y, 0) })
                    MX.Prim(PrimitiveType.Cube, t, s, s.x == 0 ? new Vector3(hw * 2f, 0.06f, 0.06f) : new Vector3(0.06f, 0.06f, hw * 2f), steel);
            // scissor gate on the open side: closes (scale X) when the lift goes
            L.gate = new GameObject("gate").transform;
            L.gate.SetParent(t, false);
            L.gate.localPosition = new Vector3(-hw, 0, hw);
            L.gate.localScale = new Vector3(0.08f, 1f, 1f);
            for (int i = 0; i < 12; i++)
            {
                float u = (i + 0.5f) / 12f * hw * 2f;
                MX.Prim(PrimitiveType.Cube, L.gate, new Vector3(u, 1.3f, 0), new Vector3(0.03f, 2.7f, 0.03f), yel).transform.localRotation = Quaternion.Euler(0, 0, i % 2 == 0 ? 12f : -12f);
            }
            MX.Prim(PrimitiveType.Cube, t, new Vector3(hw - 0.12f, 1.25f, hw - 0.25f), new Vector3(0.1f, 0.5f, 0.3f), dark);
            L.button = MX.Prim(PrimitiveType.Cylinder, t, new Vector3(hw - 0.175f, 1.35f, hw - 0.25f), new Vector3(0.11f, 0.02f, 0.11f), MX.Mat(Color.red, 0.5f, 2f)).GetComponent<Renderer>();
            L.button.transform.localRotation = Quaternion.Euler(0, 0, 90);
            MX.Prim(PrimitiveType.Cube, t, new Vector3(0, top + 0.35f, hw + 0.02f), new Vector3(1.8f, 0.45f, 0.06f), purple);
            MX.Text(t, new Vector3(0, top + 0.38f, hw + 0.06f), "SERVICE LIFT", new Color(1f, 0.88f, 0.4f), 0.022f, 96).transform.localRotation = Quaternion.Euler(0, 180, 0);
            L.lamp = MX.Prim(PrimitiveType.Sphere, t, new Vector3(0.75f, top + 0.35f, hw + 0.05f), Vector3.one * 0.16f, MX.Mat(Color.red, 0.5f, 3f)).GetComponent<Renderer>();
            L.light = new GameObject("lift_light").AddComponent<Light>();
            L.light.transform.SetParent(t, false);
            L.light.transform.localPosition = new Vector3(0, top - 0.3f, 0);
            L.light.type = LightType.Point; L.light.range = 5f; L.light.intensity = 1.6f; L.light.shadows = LightShadows.None;
            return L;
        }

        void LiftLamp(LiftCage L, bool ok)
        {
            Color lc = ok ? new Color(0.2f, 1f, 0.35f) : new Color(1f, 0.15f, 0.1f);
            L.lamp.sharedMaterial = MX.Mat(lc, 0.5f, 3f);
            L.button.sharedMaterial = MX.Mat(lc, 0.5f, 2f);
            L.light.color = lc;
        }

        bool InCage(LiftCage L)
        {
            Vector3 local = L.root.InverseTransformPoint(player.transform.position);
            return Mathf.Abs(local.x) < 0.9f && Mathf.Abs(local.z) < 0.9f && Mathf.Abs(local.y) < 1.5f;
        }

        // keep the player standing inside a moving cage
        void HoldInCage(LiftCage L)
        {
            Vector3 local = L.root.InverseTransformPoint(player.transform.position);
            local.x = Mathf.Clamp(local.x, -0.7f, 0.7f); local.z = Mathf.Clamp(local.z, -0.7f, 0.7f); local.y = 0.13f;
            player.Teleport(L.root.TransformPoint(local));
        }

        void BuildLift() { exitLift = BuildLiftCage(J.T(ch["exit"])); liftT = -1f; }

        // the Play Wing exit: step in once it's powered, the gate slams, down you go
        void TickLift(float dt)
        {
            bool ok = ExitOk();
            LiftLamp(exitLift, ok);
            if (liftT < 0f)
            {
                if (!InCage(exitLift)) return;
                if (ok)
                {
                    liftT = 0f;
                    Sfx.Play("slam", 0.8f);
                    Say("The gate slams shut. Going down...", 2.5f);
                    foreach (var e in enemies) if (e != null) { e.stun = 8f; e.hunter = false; }
                }
                else if (exitMsgT <= 0f)
                {
                    exitMsgT = 3f;
                    Say(J.GS(ch, "exit_locked", "The lift has no power."), 3f);
                    SalLine("saldgs_14", 0.9f);   // QF4: waiting for a lift
                    Sfx.Play("buzz", 0.4f);
                }
                return;
            }
            liftT += dt;
            exitLift.gate.localScale = new Vector3(Mathf.Lerp(0.08f, 1f, Mathf.Clamp01(liftT / 0.6f)), 1f, 1f);
            if (liftT > 0.9f)
            {
                float k = liftT - 0.9f;
                if (k < dt * 1.5f) { Sfx.Play("creak", 0.9f, 0.6f); Shake(0.35f); }
                exitLift.root.position = exitLift.home + Vector3.down * (k * k * 1.1f);
                HoldInCage(exitLift);
                shake = Mathf.Max(shake, 0.06f);
                fadeA = Mathf.Clamp01((liftT - 1.6f) / 1.6f);
            }
            if (liftT > 3.4f)
            {
                liftT = -1f;
                FinishPart();
                fadeA = 0f;
            }
        }

        // the lift ride in the middle of the last chase: Omega hits the cage as it drops, you come up on the other side of the factory
        void SetupRide(Dictionary<string, object> cfg)
        {
            rideA = rideB = null; rideT = -1f;
            if (!J.Has(cfg, "ride")) return;
            var r = J.D(cfg["ride"]);
            rideA = BuildLiftCage(J.T(r["from"]));
            rideB = BuildLiftCage(J.T(r["to"]));
            rideOmega = J.T(r["omega"]);
            LiftLamp(rideA, !Flag("rode_lift"));
            LiftLamp(rideB, true);
        }

        public Vector2Int RideOmegaTile() { return rideOmega; }

        void TickRide(float dt)
        {
            if (rideA == null) return;
            Enemy om = null;
            foreach (var e in enemies) if (e != null && e.kind == "omega") om = e;
            if (rideT < 0f)
            {
                if (Flag("rode_lift") || !InCage(rideA)) return;
                rideT = 0f; rideSlam = false; rideJump = false;
                Sfx.Play("slam", 0.8f);
                Say("Going down! Hold on!", 2.5f);
                return;
            }
            rideT += dt;
            if (rideT < 3.0f)
            {
                rideA.gate.localScale = new Vector3(Mathf.Lerp(0.08f, 1f, Mathf.Clamp01(rideT / 0.5f)), 1f, 1f);
                if (rideT > 0.5f && om != null) om.stun = Mathf.Max(om.stun, 1f);       // he can't get through the gate
                float k = Mathf.Max(0f, rideT - 0.6f);
                rideA.root.position = rideA.home + Vector3.down * (k * k * 0.9f);
                HoldInCage(rideA);
                shake = Mathf.Max(shake, 0.07f);
                if (!rideSlam && rideT > 1.2f)
                {
                    // Omega reaches the shaft and slams the cage roof
                    rideSlam = true;
                    Sfx.Play("slam", 1f, 0.7f); Sfx.Play("creak", 1f, 0.5f); Shake(1.1f);
                    Speak("omega", "YOU CAN'T RIDE AWAY FROM ME, SALDGS!");
                    if (om != null && MX.Flat(om.transform.position, rideA.home) < 12f)
                    {
                        om.transform.position = rideA.home + rideA.root.forward * 1.6f;
                        om.transform.rotation = Quaternion.LookRotation(-rideA.root.forward);
                    }
                }
                fadeA = Mathf.Clamp01((rideT - 1.8f) / 1.0f);
                return;
            }
            if (!rideJump)
            {
                // fade covers the swap: you come up in the other cage, Omega takes the long way round
                rideJump = true;
                rideA.root.position = rideA.home;
                rideA.gate.localScale = new Vector3(0.08f, 1f, 1f);
                LiftLamp(rideA, false);
                rideB.root.position = rideB.home + Vector3.down * 3f;
                rideB.gate.localScale = Vector3.one;
                HoldInCage(rideB);
                player.Face(rideB.root.forward);
                if (om != null) { om.transform.position = MX.W(rideOmega); om.stun = 3f; om.ForceChase(99f); om.stun = 3f; }
                Sfx.Play("creak", 0.8f, 0.8f);
            }
            float up = Mathf.Clamp01((rideT - 3.0f) / 2.2f);
            rideB.root.position = rideB.home + Vector3.down * (3f * (1f - up * up * (3f - 2f * up)));
            fadeA = 1f - Mathf.Clamp01((rideT - 3.0f) / 0.8f);
            if (rideT < 5.4f) { HoldInCage(rideB); shake = Mathf.Max(shake, 0.05f); return; }
            rideB.gate.localScale = new Vector3(Mathf.Lerp(1f, 0.08f, Mathf.Clamp01((rideT - 5.4f) / 0.5f)), 1f, 1f);
            if (rideT < 5.9f) { HoldInCage(rideB); return; }
            rideB.root.position = rideB.home;
            rideT = -1f;
            fadeA = 0f;
            SetFlag("rode_lift");
            Sfx.Play("chime", 0.6f);
            Say("He's coming the long way round. Get to the Innovation lab doors and the cracked ceiling!", 4f);
            checkpoint = SaveCheckpoint();
        }

        // ================================================================ cracked ceiling trap (last chase)
        class CeilTrap
        {
            public List<Vector2Int> tiles = new List<Vector2Int>();
            public Vector2Int jack;
            public float hold = 0.8f, prog, msgT;
            public bool done;
            public Transform root;
        }
        CeilTrap ceil;

        void SetupCeiling(Dictionary<string, object> cfg)
        {
            if (ceil != null && ceil.root != null) Destroy(ceil.root.gameObject);
            ceil = null;
            if (!J.Has(cfg, "ceiling")) return;
            var cd = J.D(cfg["ceiling"]);
            ceil = new CeilTrap { jack = J.T(cd["jack"]), hold = J.GF(cd, "hold", 0.8f) };
            foreach (var o in J.L(cd["tiles"])) ceil.tiles.Add(J.T(o));
            ceil.root = new GameObject("CeilingTrap").transform;
            ceil.root.SetParent(chRoot, false);
            var slabM = MX.Mat(new Color(0.42f, 0.41f, 0.4f), 0.15f);
            var crackM = MX.Mat(new Color(0.03f, 0.03f, 0.03f));
            var rnd = new System.Random(5);
            foreach (var t in ceil.tiles)
            {
                float h = level.Ceil(t);
                var c = MX.W(t);
                // a sagging, cracked slab with rebar poking out and dust trickling down
                var s = MX.Prim(PrimitiveType.Cube, ceil.root, c + Vector3.up * (h - 0.2f), new Vector3(MX.S * 0.98f, 0.3f, MX.S * 0.98f), slabM);
                s.transform.rotation = Quaternion.Euler((float)rnd.NextDouble() * 6f - 3f, 0, (float)rnd.NextDouble() * 6f - 3f);
                for (int i = 0; i < 5; i++)
                {
                    var cr = MX.Prim(PrimitiveType.Cube, ceil.root, c + new Vector3((float)rnd.NextDouble() * 1.4f - 0.7f, h - 0.36f, (float)rnd.NextDouble() * 1.4f - 0.7f), new Vector3(0.7f, 0.02f, 0.03f), crackM);
                    cr.transform.rotation = Quaternion.Euler(0, (float)rnd.NextDouble() * 180f, 0);
                }
                for (int i = 0; i < 3; i++)
                {
                    var rb = MX.Prim(PrimitiveType.Cylinder, ceil.root, c + new Vector3((float)rnd.NextDouble() - 0.5f, h - 0.55f, (float)rnd.NextDouble() - 0.5f), new Vector3(0.025f, 0.25f, 0.025f), MX.Mat(new Color(0.35f, 0.2f, 0.12f), 0.4f, 0f, 0.8f));
                    rb.transform.rotation = Quaternion.Euler((float)rnd.NextDouble() * 40f - 20f, 0, (float)rnd.NextDouble() * 40f - 20f);
                }
                Dust(ceil.root, c + Vector3.up * (h - 0.4f), 6f);
            }
            // the support release on the wall inside Innovation
            var jp = MX.W(ceil.jack);
            var j = new GameObject("support_release").transform;
            j.SetParent(ceil.root, false);
            j.position = jp;
            Vector3 toTrap = MX.W(ceil.tiles[0]) - jp; toTrap.y = 0;
            j.rotation = Quaternion.LookRotation(toTrap.sqrMagnitude > 0.01f ? -toTrap.normalized : Vector3.forward);
            var yel = MX.Mat(new Color(0.95f, 0.75f, 0.1f), 0.45f);
            var blk = MX.Mat(new Color(0.06f, 0.06f, 0.07f), 0.4f);
            MX.Prim(PrimitiveType.Cube, j, new Vector3(0, 0.6f, 0), new Vector3(0.5f, 1.2f, 0.4f), yel, true);
            for (int i = 0; i < 4; i++) MX.Prim(PrimitiveType.Cube, j, new Vector3(0, 0.2f + i * 0.25f, -0.205f), new Vector3(0.5f, 0.1f, 0.01f), blk).transform.localRotation = Quaternion.Euler(0, 0, 30f);
            MX.Prim(PrimitiveType.Cylinder, j, new Vector3(0, 1.45f, 0), new Vector3(0.09f, 0.3f, 0.09f), MX.Mat(Color.red, 0.5f, 1.8f));
            MX.Prim(PrimitiveType.Sphere, j, new Vector3(0, 1.78f, 0), Vector3.one * 0.18f, MX.Mat(Color.red, 0.5f, 1.8f));
            MX.Text(j, new Vector3(0, 2.15f, 0), "CEILING SUPPORT RELEASE", new Color(1f, 0.85f, 0.2f), 0.012f, 64).gameObject.AddComponent<Billboard>();
            // steel cable from the release up to the cracked ceiling
            var lr = j.gameObject.AddComponent<LineRenderer>();
            lr.positionCount = 3;
            lr.SetPositions(new[] { jp + Vector3.up * 1.6f, jp + Vector3.up * (level.Ceil(ceil.jack) - 0.1f), MX.W(ceil.tiles[0]) + Vector3.up * (level.Ceil(ceil.tiles[0]) - 0.3f) });
            lr.startWidth = lr.endWidth = 0.03f;
            lr.material = MX.Mat(new Color(0.5f, 0.5f, 0.52f), 0.6f, 0f, 1f);
        }

        GameObject Dust(Transform parent, Vector3 pos, float rate)
        {
            var go = new GameObject("dust");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(90, 0, 0);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.startLifetime = 2.2f; m.startSpeed = 0.4f; m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.12f);
            m.startColor = new Color(0.7f, 0.65f, 0.55f, 0.5f); m.gravityModifier = 0.15f; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 300;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(1.6f, 1.6f, 0.1f);
            var r = go.GetComponent<ParticleSystemRenderer>(); r.material = SteamVent.SteamMat(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return go;
        }

        void TickCeiling(float dt)
        {
            if (ceil == null || ceil.done) return;
            ceil.msgT -= dt;
            bool near = MX.Flat(player.transform.position, MX.W(ceil.jack)) < 2.7f;
            if (player.magnet && near)
            {
                ceil.prog += dt;
                if (ceil.prog < ceil.hold) return;
                Enemy om = null;
                foreach (var e in enemies) if (e != null && e.kind == "omega") om = e;
                bool under = false;
                if (om != null) foreach (var t in ceil.tiles) if (MX.Flat(om.transform.position, MX.W(t)) < MX.S * 1.4f) under = true;
                if (!under)
                {
                    ceil.prog = 0f;
                    if (ceil.msgT <= 0f) { ceil.msgT = 3f; Say("Not yet! Wait until Omega is right under the cracked ceiling.", 2.5f); Sfx.Play("buzz", 0.3f); }
                    return;
                }
                CollapseCeiling(om);
            }
            else ceil.prog = Mathf.Max(0f, ceil.prog - dt);
        }

        void CollapseCeiling(Enemy om)
        {
            ceil.done = true;
            Sfx.Play("slam", 1f); Sfx.Play("slam", 0.8f, 0.6f); Sfx.Play("scream", 0.7f, 0.7f);
            Shake(1.4f);
            Vector3 at = om.transform.position;
            enemies.Remove(om);
            Destroy(om.gameObject);
            // the slabs come down for real
            var rnd = new System.Random(9);
            var slabM = MX.Mat(new Color(0.42f, 0.41f, 0.4f), 0.15f);
            foreach (Transform c in ceil.root) if (c.name != "support_release") c.gameObject.SetActive(false);
            foreach (var t in ceil.tiles)
            {
                var c = MX.W(t);
                for (int i = 0; i < 7; i++)
                {
                    var g = MX.Prim(PrimitiveType.Cube, ceil.root, c + new Vector3((float)rnd.NextDouble() * 1.6f - 0.8f, level.Ceil(t) - 0.4f - i * 0.15f, (float)rnd.NextDouble() * 1.6f - 0.8f),
                        new Vector3(0.5f + (float)rnd.NextDouble() * 0.6f, 0.25f + (float)rnd.NextDouble() * 0.2f, 0.5f + (float)rnd.NextDouble() * 0.6f), slabM, true);
                    g.transform.rotation = Random.rotation;
                    var rb = g.AddComponent<Rigidbody>();
                    rb.mass = 40f;
                    rb.angularVelocity = Random.insideUnitSphere * 3f;
                }
                Dust(ceil.root, c + Vector3.up * 1.2f, 0f).GetComponent<ParticleSystem>().Emit(120);
                level.dynBlock[t.x, t.y] = true;
            }
            BuildBuriedOmega(at);
            chaseMode = false;
            trapDone = true;
            SetFlag("omega_buried");
            Speak("omega", "SALD-");
            Say("The ceiling came down on Omega! Now free Allas: purge the mxm tank in the Innovation lab.", 5f);
            checkpoint = SaveCheckpoint();
        }

        // Omega pinned under the rubble, screen glitching red (also rebuilt when you retry from a checkpoint)
        void BuildBuriedOmega(Vector3 at)
        {
            var b = new GameObject("OmegaBuried").transform;
            b.SetParent(chRoot, false);
            b.position = at + Vector3.down * 1.3f;
            b.rotation = Quaternion.Euler(55f, Random.Range(0f, 360f), 0f);
            MXModel.Build("omega", b, 1f, null);
            var rig = b.GetComponentInChildren<OmegaRig>();
            if (rig != null) { rig.SetRed(true); rig.stunned = true; }
            var slabM = MX.Mat(new Color(0.4f, 0.39f, 0.38f), 0.15f);
            for (int i = 0; i < 12; i++)
            {
                var p = at + new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(0.1f, 0.6f), Random.Range(-1.4f, 1.4f));
                var g = MX.Prim(PrimitiveType.Cube, b.parent, p, new Vector3(Random.Range(0.5f, 1.1f), Random.Range(0.3f, 0.6f), Random.Range(0.5f, 1.1f)), slabM, true);
                g.transform.rotation = Random.rotation;
            }
            var l = new GameObject("buried_glow").AddComponent<Light>();
            l.transform.SetParent(b.parent, false);
            l.transform.position = at + Vector3.up * 0.6f;
            l.type = LightType.Point; l.range = 4f; l.intensity = 1.5f; l.color = new Color(1f, 0.15f, 0.1f); l.shadows = LightShadows.None;
        }

        void RebuildCeilingAfterRetry()
        {
            var cfg = J.D(J.Get(ch, "chase_cfg"));
            if (cfg == null || !J.Has(cfg, "ceiling")) return;
            var cd = J.D(cfg["ceiling"]);
            var tiles = new List<Vector2Int>();
            foreach (var o in J.L(cd["tiles"])) { var t = J.T(o); tiles.Add(t); level.dynBlock[t.x, t.y] = true; }
            BuildBuriedOmega((MX.W(tiles[0]) + MX.W(tiles[tiles.Count - 1])) * 0.5f);
        }

        // ================================================================ the finale
        Transform fin, finOmega, finCage, finCover, finPlate, finOmegaHead;
        OmegaRig finRig;
        Vector3 finO = new Vector3(-320f, -120f, 0f);
        string finPhase = "";
        float finT, phaseT, cageV, hangY, omegaVy, camPitch, camRoll, fallV;
        Vector3 zipFrom, coverV;
        bool zipping, zipped, grabbed;
        readonly List<Light> finFlicker = new List<Light>();
        Vector3 FW(float x, float y, float z) { return finO + new Vector3(x, y, z); }

        void StartFinale()
        {
            SetFlag("finale_ready");
            checkpoint = SaveCheckpoint();       // dying here puts you straight back at the start of the finale
            if (fin != null) Destroy(fin.gameObject);
            BuildFinaleSet();
            chaseMode = false;
            state = "finale";
            ui = "";
            player.battery = 100f; player.stamina = 100f; player.maskOn = false; player.flashOn = true; player.hidden = false;
            player.lockMove = false; player.noLaser = true; player.laserCd = 0f;
            player.Teleport(FW(0, 0.05f, 4f));
            player.Face(Vector3.back);
            finT = 0f; phaseT = 0f; finPhase = "burst";
            zipping = zipped = grabbed = false;
            cageV = 0f; hangY = -3.7f; omegaVy = 0f; fallV = 0f; camPitch = 0f; camRoll = 0f;
            fadeA = 1f;
            finPrompt = "";
            msgT = 0f; subT = 0f;
        }

        void BuildFinaleSet()
        {
            fin = new GameObject("Finale").transform;
            fin.SetParent(chRoot, false);
            fin.position = finO;
            finFlicker.Clear();
            var wallM = MX.Mat(new Color(0.16f, 0.2f, 0.22f), 0.3f);
            var floorM = MX.Mat(new Color(0.11f, 0.11f, 0.13f), 0.5f);
            var dark = MX.Mat(new Color(0.03f, 0.03f, 0.035f));
            var steel = MX.Mat(new Color(0.32f, 0.33f, 0.36f), 0.55f, 0f, 0.85f);
            var yel = MX.Mat(new Color(0.95f, 0.75f, 0.1f), 0.45f);
            var blk = MX.Mat(new Color(0.06f, 0.06f, 0.07f), 0.4f);
            var purple = MX.Mat(new Color(0.42f, 0.0f, 0.62f), 0.45f);
            System.Func<Vector3, Vector3, Material, GameObject> box = (c, s, m) => MX.Prim(PrimitiveType.Cube, fin, c, s, m, true);
            // the lab: floor up to the shaft edge, walls, ceiling
            box(new Vector3(0, -0.1f, 1.5f), new Vector3(12f, 0.2f, 17f), floorM);
            box(new Vector3(0, 7.1f, 1.5f), new Vector3(12f, 0.2f, 17f), wallM);
            foreach (float sx in new[] { -6.15f, 6.15f }) box(new Vector3(sx, 3.5f, 5f), new Vector3(0.3f, 7f, 24f), wallM);
            // back wall with the big vent opening, and the vent tunnel behind it
            box(new Vector3(-3.9f, 3.5f, -7.15f), new Vector3(4.6f, 7f, 0.3f), wallM);
            box(new Vector3(3.9f, 3.5f, -7.15f), new Vector3(4.6f, 7f, 0.3f), wallM);
            box(new Vector3(0, 5.1f, -7.15f), new Vector3(3.2f, 3.8f, 0.3f), wallM);
            box(new Vector3(0, 1.6f, -11f), new Vector3(3.6f, 3.6f, 0.3f), dark);
            box(new Vector3(0, -0.05f, -9f), new Vector3(3.6f, 0.1f, 4f), dark);
            box(new Vector3(0, 3.25f, -9f), new Vector3(3.6f, 0.1f, 4f), dark);
            foreach (float sx in new[] { -1.75f, 1.75f }) box(new Vector3(sx, 1.6f, -9f), new Vector3(0.1f, 3.3f, 4f), dark);
            foreach (float sx in new[] { -1.65f, 1.65f }) MX.Prim(PrimitiveType.Cube, fin, new Vector3(sx, 1.6f, -7.0f), new Vector3(0.12f, 3.3f, 0.12f), steel);
            MX.Prim(PrimitiveType.Cube, fin, new Vector3(0, 3.22f, -7.0f), new Vector3(3.4f, 0.12f, 0.12f), steel);
            finCover = new GameObject("vent_cover").transform;
            finCover.SetParent(fin, false);
            finCover.localPosition = new Vector3(0, 1.6f, -6.98f);
            MX.Prim(PrimitiveType.Cube, finCover, Vector3.zero, new Vector3(3.2f, 3.1f, 0.05f), steel);
            for (int i = 0; i < 10; i++) MX.Prim(PrimitiveType.Cube, finCover, new Vector3(0, -1.35f + i * 0.3f, -0.04f), new Vector3(3.0f, 0.1f, 0.04f), blk).transform.localRotation = Quaternion.Euler(35f, 0, 0);
            // the shaft past the edge: deep, lit by strip lights, with a lit floor far below
            foreach (float sx in new[] { -6.15f, 6.15f }) box(new Vector3(sx, -10f, 13.6f), new Vector3(0.3f, 80f, 7.6f), wallM);
            box(new Vector3(0, -10f, 17.5f), new Vector3(12f, 80f, 0.3f), wallM);
            box(new Vector3(0, 30f, 13.6f), new Vector3(12f, 0.3f, 8f), wallM);
            box(new Vector3(0, -48.5f, 13.6f), new Vector3(12f, 1f, 8f), floorM);
            for (int i = 0; i < 6; i++) MX.Prim(PrimitiveType.Cube, fin, new Vector3(-3.75f + i * 1.5f, -47.98f, 13.6f), new Vector3(0.6f, 0.02f, 6f), i % 2 == 0 ? yel : blk).transform.localRotation = Quaternion.Euler(0, 30f, 0);
            for (float y = -46f; y < 29f; y += 4f)
                foreach (float sx in new[] { -5.95f, 5.95f })
                    MX.Prim(PrimitiveType.Cube, fin, new Vector3(sx, y, 13.6f), new Vector3(0.06f, 0.12f, 3.2f), MX.Mat(new Color(1f, 0.55f, 0.2f), 0.4f, 2.5f));
            foreach (float y in new[] { 4f, -10f, -24f, -40f })
                FLight(new Vector3(0, y, 15.5f), y < -30f ? new Color(1f, 0.2f, 0.15f) : new Color(1f, 0.6f, 0.3f), 14f, 2f, false);
            // hazard edge and a bent railing at the pit
            for (int i = 0; i < 12; i++)
                MX.Prim(PrimitiveType.Cube, fin, new Vector3(-5.5f + i, 0.01f, 9.7f), new Vector3(0.5f, 0.02f, 0.5f), i % 2 == 0 ? yel : blk).transform.localRotation = Quaternion.Euler(0, 45f, 0);
            for (int i = 0; i < 5; i++) MX.Prim(PrimitiveType.Cylinder, fin, new Vector3(-5f + i * 2.5f, 0.5f, 9.85f), new Vector3(0.06f, 0.5f, 0.06f), yel);
            var rail = MX.Prim(PrimitiveType.Cube, fin, new Vector3(-3.5f, 1.0f, 9.85f), new Vector3(5f, 0.06f, 0.06f), yel);
            rail.transform.localRotation = Quaternion.Euler(0, 0, -8f);
            MX.Text(fin, new Vector3(0, 6.2f, 17.3f), "FREIGHT LIFT  B-0", new Color(1f, 0.85f, 0.25f), 0.06f, 128).transform.localRotation = Quaternion.Euler(0, 180, 0);

            // the freight lift hanging in the shaft, with the magnet plate facing you
            finCage = new GameObject("freight_lift").transform;
            finCage.SetParent(fin, false);
            finCage.localPosition = new Vector3(0, 0.9f, 13.6f);
            var cg = finCage;
            MX.Prim(PrimitiveType.Cube, cg, new Vector3(0, -0.1f, 0), new Vector3(3.2f, 0.2f, 3.2f), MX.Mat(new Color(0.24f, 0.25f, 0.27f), 0.5f, 0f, 0.8f), true);
            foreach (var c in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) })
                MX.Prim(PrimitiveType.Cube, cg, new Vector3(c.x * 1.55f, 1.6f, c.y * 1.55f), new Vector3(0.12f, 3.2f, 0.12f), steel);
            MX.Prim(PrimitiveType.Cube, cg, new Vector3(0, 3.25f, 0), new Vector3(3.3f, 0.15f, 3.3f), steel);
            for (int i = 1; i < 10; i++)
            {
                float u = -1.55f + i * 0.31f;
                MX.Prim(PrimitiveType.Cylinder, cg, new Vector3(u, 1.6f, 1.55f), new Vector3(0.035f, 1.6f, 0.035f), steel);
                MX.Prim(PrimitiveType.Cylinder, cg, new Vector3(-1.55f, 1.6f, u), new Vector3(0.035f, 1.6f, 0.035f), steel);
                MX.Prim(PrimitiveType.Cylinder, cg, new Vector3(1.55f, 1.6f, u), new Vector3(0.035f, 1.6f, 0.035f), steel);
            }
            // invisible cage walls so you can't step off while it moves (front stays open to land on)
            foreach (var w in new[] { new Vector3(0, 1.6f, 1.62f), new Vector3(-1.62f, 1.6f, 0), new Vector3(1.62f, 1.6f, 0) })
            {
                var bc = new GameObject("cage_wall").AddComponent<BoxCollider>();
                bc.transform.SetParent(cg, false);
                bc.transform.localPosition = w;
                bc.size = w.z != 0 ? new Vector3(3.2f, 3.2f, 0.1f) : new Vector3(0.1f, 3.2f, 3.2f);
            }
            MX.Prim(PrimitiveType.Cylinder, cg, new Vector3(0, 18f, 0), new Vector3(0.08f, 14.7f, 0.08f), blk);       // hoist cable
            for (int i = 0; i < 10; i++) MX.Prim(PrimitiveType.Cube, cg, new Vector3(-1.4f + i * 0.31f, 0.01f, -1.5f), new Vector3(0.16f, 0.02f, 0.14f), i % 2 == 0 ? yel : blk);
            // magnet plate on an arm at the front edge
            MX.Prim(PrimitiveType.Cube, cg, new Vector3(0, 1.5f, -1.65f), new Vector3(0.2f, 0.2f, 0.3f), steel);
            finPlate = MX.Prim(PrimitiveType.Cylinder, cg, new Vector3(0, 1.5f, -1.85f), new Vector3(0.7f, 0.04f, 0.7f), MX.Mat(new Color(0.25f, 0.6f, 1f), 0.6f, 3f)).transform;
            finPlate.localRotation = Quaternion.Euler(90, 0, 0);
            MX.Prim(PrimitiveType.Cylinder, cg, new Vector3(0, 1.5f, -1.83f), new Vector3(0.82f, 0.03f, 0.82f), steel).transform.localRotation = Quaternion.Euler(90, 0, 0);
            MX.Text(cg, new Vector3(0, 2.05f, -1.9f), "MAGNET PLATE", new Color(0.6f, 0.85f, 1f), 0.014f, 64);
            var pl = FLight(new Vector3(0, 2.4f, 11.6f), new Color(0.3f, 0.6f, 1f), 7f, 2.2f, false);
            pl.transform.SetParent(cg, true);
            var cl = FLight(new Vector3(0, 3.0f, 13.6f), new Color(1f, 0.85f, 0.6f), 5f, 1.3f, true);
            cl.transform.SetParent(cg, true);

            // the drained tank, and Allas standing beside it
            MX.Prim(PrimitiveType.Cylinder, fin, new Vector3(-4f, 0.15f, -3.5f), new Vector3(2.2f, 0.15f, 2.2f), steel);
            MX.Prim(PrimitiveType.Cylinder, fin, new Vector3(-4f, 1.9f, -3.5f), new Vector3(2.0f, 1.6f, 2.0f), MX.Glass(new Color(0.9f, 0.5f, 0.8f), 0.18f));
            MX.Prim(PrimitiveType.Cylinder, fin, new Vector3(-4f, 0.35f, -3.5f), new Vector3(1.9f, 0.05f, 1.9f), MX.Mat(new Color(0.85f, 0.2f, 0.6f), 0.8f, 0.8f));
            MX.Prim(PrimitiveType.Cylinder, fin, new Vector3(-4f, 3.6f, -3.5f), new Vector3(2.2f, 0.15f, 2.2f), steel);
            MX.Text(fin, new Vector3(-4f, 4.1f, -2.3f), "MXM TANK", new Color(1f, 0.4f, 0.8f), 0.03f, 96);
            var al = new GameObject("Allas").transform;
            al.SetParent(fin, false);
            al.localPosition = new Vector3(-2.2f, 0, -2.2f);
            al.localRotation = Quaternion.Euler(0, 160f, 0);
            MXModel.Build("allas", al, 1f, null);
            // a couple of lab benches with glowing monitors
            foreach (var bp in new[] { new Vector3(4f, 0, -3f), new Vector3(4f, 0, 2f) })
            {
                MX.Prim(PrimitiveType.Cube, fin, bp + new Vector3(0, 0.45f, 0), new Vector3(1.2f, 0.9f, 2.6f), steel, true);
                MX.Prim(PrimitiveType.Cube, fin, bp + new Vector3(0, 1.2f, 0), new Vector3(0.5f, 0.5f, 0.06f), MX.Mat(new Color(0.2f, 0.9f, 0.6f), 0.9f, 1.8f)).transform.localRotation = Quaternion.Euler(0, 90, 0);
            }
            FLight(new Vector3(0, 5f, -5.5f), new Color(1f, 0.15f, 0.12f), 12f, 2.2f, true);
            FLight(new Vector3(-3f, 5.5f, 1f), new Color(0.55f, 0.25f, 0.9f), 14f, 1.6f, true);
            FLight(new Vector3(-4f, 2f, -3.5f), new Color(1f, 0.35f, 0.75f), 6f, 1.4f, false);

            // Omega, waiting in the dark inside the vent
            finOmega = new GameObject("FinaleOmega").transform;
            finOmega.SetParent(fin, false);
            finOmega.localPosition = new Vector3(0, 0, -10f);
            finOmega.localRotation = Quaternion.identity;
            finOmegaHead = MXModel.Build("omega", finOmega, 1f, null);
            finRig = finOmega.GetComponentInChildren<OmegaRig>();
            if (finRig != null) finRig.SetRed(true);
            MX.SetLayer(finOmega.gameObject, 2);
        }

        Light FLight(Vector3 lp, Color c, float range, float inten, bool flicker)
        {
            var l = new GameObject("fin_light").AddComponent<Light>();
            l.transform.SetParent(fin, false);
            l.transform.localPosition = lp;
            l.type = LightType.Point; l.range = range; l.intensity = inten; l.color = c; l.shadows = LightShadows.None;
            if (flicker) finFlicker.Add(l);
            return l;
        }

        Vector3 OmegaHeadPos() { return finOmegaHead != null ? finOmegaHead.position : finOmega.position + Vector3.up * 3.6f; }

        void FinaleDie(string why)
        {
            finPrompt = "";
            fadeA = 0f;
            player.noLaser = false; player.lockMove = false;
            state = "play";
            Die("omega", why);
        }

        void Phase(string p) { finPhase = p; phaseT = 0f; }

        void TickFinale(float raw)
        {
            if (ending) { TickEnding(raw); return; }
            float slow = finPhase == "qte" ? 0.3f : 1f;
            float dt = raw * slow;
            finT += dt; phaseT += dt;
            msgT -= raw; subT -= raw;
            shake = Mathf.Max(0f, shake - raw * 1.5f);
            if (finPhase != "black" && finPhase != "drop") fadeA = Mathf.Max(0f, fadeA - raw * 1.5f);
            foreach (var l in finFlicker) if (l != null) l.enabled = Random.value > (finPhase == "grab" || finPhase == "qte" ? 0.25f : 0.04f);
            Vector3 cagePos = finCage.position;

            // ------------------------------------------------ the player
            bool cameraFree = finPhase != "drop" && finPhase != "black";
            if (cameraFree)
            {
                if (zipped)
                {
                    Vector3 local = finCage.InverseTransformPoint(player.transform.position);
                    local.x = Mathf.Clamp(local.x, -1.2f, 1.2f); local.z = Mathf.Clamp(local.z, -1.3f, 1.2f); local.y = 0.02f;
                    player.Teleport(finCage.TransformPoint(local));
                }
                player.lockMove = zipping || zipped;
                player.Tick(raw, true);
                if (zipping)
                {
                    float k = Mathf.Clamp01(phaseZip / 0.65f);
                    phaseZip += raw;
                    Vector3 to = finCage.TransformPoint(new Vector3(0, 0.02f, -0.6f));
                    Vector3 p = Vector3.Lerp(zipFrom, to, k * k * (3f - 2f * k)) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.4f;
                    player.Teleport(p);
                    if (k >= 1f) { zipping = false; zipped = true; Sfx.Play("slam", 0.6f, 1.3f); Shake(0.4f); }
                }
                else if (!zipped && player.magnet)
                {
                    Vector3 cp = player.cam.transform.position;
                    Vector3 to = finPlate.position - cp;
                    if (to.magnitude < 14f && Vector3.Angle(player.cam.transform.forward, to) < 25f)
                    {
                        zipping = true; phaseZip = 0f; zipFrom = player.transform.position;
                        finPrompt = "";
                        Sfx.Play("zap", 0.7f, 0.7f); Sfx.Play("whoosh", 0.9f);
                    }
                }
                if (!zipped && !zipping && player.transform.position.y < finO.y - 3f) { FinaleDie("You fell into the freight shaft."); return; }
            }

            // ------------------------------------------------ Omega and the lift
            switch (finPhase)
            {
                case "burst":
                    if (phaseT < 1.2f) { finCover.localPosition = new Vector3(Random.Range(-0.03f, 0.03f), 1.6f, -6.98f); if (Mathf.Repeat(phaseT, 0.4f) < dt) { Sfx.Play("slam", 0.5f, 0.8f); Shake(0.25f); } }
                    else
                    {
                        Sfx.Play("slam", 1f, 0.7f); Sfx.Play("stinger", 1f); Shake(0.9f);
                        coverV = new Vector3(Random.Range(-1.5f, 1.5f), 2.5f, 9f);
                        finPrompt = "THE LIFT!  Turn around and HOLD E on the blue magnet plate";
                        Phase("emerge");
                    }
                    break;
                case "emerge":
                    {
                        float k = Mathf.Clamp01(phaseT / 1.1f);
                        finOmega.localPosition = new Vector3(0, 0, Mathf.Lerp(-10f, -6f, k));
                        finOmega.localScale = new Vector3(1f, Mathf.Lerp(0.7f, 1f, Mathf.Clamp01((phaseT - 0.6f) / 0.5f)), 1f);
                        finOmega.localRotation = Quaternion.identity;
                        if (finRig != null) finRig.Loop("Run", 0.7f);
                        if (k >= 1f)
                        {
                            if (finRig != null) finRig.Once("Roar", 1.2f);
                            Sfx.Play("scream", 0.9f, 0.6f);
                            Speak("omega", "SAAALDGS!");
                            Phase("roar");
                        }
                    }
                    break;
                case "roar":
                    if (phaseT > 1.1f) Phase("charge");
                    break;
                case "charge":
                    {
                        // full speed: straight at you, or at the shaft edge once you've swung across
                        Vector3 target = zipped || zipping ? FW(0, 0, 9.4f) : player.transform.position;
                        Vector3 d = target - finOmega.position; d.y = 0;
                        float spd = zipped || zipping ? 7f : 5.4f;
                        if (d.magnitude > 0.05f) finOmega.rotation = Quaternion.LookRotation(d);
                        finOmega.position += d.normalized * Mathf.Min(d.magnitude, spd * dt);
                        if (finRig != null) finRig.Loop("Run", 1.6f);
                        if (Mathf.Repeat(phaseT, 0.32f) < dt) { Sfx.At("step", finOmega.position, 1f); Shake(0.15f); }
                        if (!zipped && !zipping && MX.Flat(finOmega.position, player.transform.position) < 1.6f) { FinaleDie("Omega caught you before you reached the lift."); return; }
                        if (zipped && d.magnitude < 0.3f) { Phase("leap"); zipFrom = finOmega.position; if (finRig != null) finRig.Once("JumpAttack", 1.2f); Sfx.Play("scream", 0.8f, 0.6f); }
                    }
                    break;
                case "leap":
                    {
                        float k = Mathf.Clamp01(phaseT / 0.7f);
                        Vector3 hang = finCage.TransformPoint(new Vector3(0, hangY, -1.9f));
                        finOmega.position = Vector3.Lerp(zipFrom, hang, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2.5f;
                        finOmega.rotation = Quaternion.LookRotation(Vector3.forward);
                        if (k >= 1f)
                        {
                            grabbed = true;
                            finOmega.SetParent(finCage, true);
                            Sfx.Play("slam", 1f); Sfx.Play("creak", 1f, 0.5f); Shake(1.2f);
                            Speak("allas", "Bye-bye, Saldgs.");
                            Say("He's got the lift!", 2.5f);
                            Phase("grab");
                        }
                    }
                    break;
                case "grab":
                    // the hoist can't take him: it stalls, groans, and starts slipping down the shaft
                    cageV = Mathf.MoveTowards(cageV, -1.8f, dt * 0.9f);
                    if (Mathf.Repeat(phaseT, 0.5f) < dt) { Sfx.Play("creak", 0.7f, Random.Range(0.4f, 0.8f)); Shake(0.3f); }
                    if (phaseT > 1.8f)
                    {
                        hangY = Mathf.MoveTowards(hangY, -1.9f, dt * 1.6f);   // climbing up over the edge
                        if (finRig != null) { finRig.reaching = true; finRig.reachTarget = player.cam.transform.position; }
                    }
                    finOmega.localPosition = new Vector3(0, hangY, -1.9f);
                    finOmega.localRotation = Quaternion.identity;
                    if (hangY <= -1.89f)
                    {
                        player.laserCd = 0f; player.battery = 100f;
                        finPrompt = "LASER HIM!   ( LEFT CLICK )";
                        Speak("omega", "GOT YOU.");
                        Phase("qte");
                    }
                    break;
                case "qte":
                    cageV = Mathf.MoveTowards(cageV, -2.2f, dt * 0.5f);
                    if (finRig != null) { finRig.reaching = true; finRig.reachTarget = player.cam.transform.position; }
                    finOmega.localPosition = new Vector3(Mathf.Sin(finT * 7f) * 0.04f, hangY, -1.9f);
                    if (Inp.MouseDown(0))
                    {
                        player.FireLaser();
                        Vector3 to = OmegaHeadPos() - player.cam.transform.position;
                        if (Vector3.Angle(player.cam.transform.forward, to) < 32f)
                        {
                            if (finRig != null) { finRig.reaching = false; finRig.Scare(); }
                            Sfx.Play("zap", 1f); Sfx.Play("scream", 1f, 0.55f); Shake(0.8f);
                            Speak("omega", "SALDGS!!!");
                            finPrompt = "";
                            finOmega.SetParent(fin, true);
                            omegaVy = 1.5f;
                            Phase("omegafall");
                        }
                        else Say("Aim at his face!", 1.5f);
                    }
                    break;
                case "omegafall":
                    omegaVy -= 14f * dt;
                    finOmega.position += new Vector3(0, omegaVy * dt, 0.6f * dt);
                    finOmega.Rotate(-70f * dt, 0, 20f * dt, Space.Self);
                    cageV = Mathf.MoveTowards(cageV, -1f, dt * 2f);
                    if (phaseT > 1.4f)
                    {
                        Sfx.Play("slam", 1f, 0.5f); Sfx.Play("creak", 1f, 0.35f); Shake(1f);
                        Say("The brakes snap.", 2f);
                        camPitch = player.cam.transform.eulerAngles.x; if (camPitch > 180f) camPitch -= 360f;
                        fallV = 2f;
                        Phase("drop");
                    }
                    break;
                case "drop":
                    {
                        // the lift tips and you go over head first
                        cageV -= 16f * dt;
                        finCage.localRotation = Quaternion.Euler(Mathf.Min(35f, phaseT * 30f), 0, Mathf.Min(10f, phaseT * 8f));
                        fallV += 21f * dt;
                        camPitch = Mathf.MoveTowards(camPitch, 86f, dt * 70f);
                        camRoll = Mathf.MoveTowards(camRoll, 18f, dt * 12f);
                        var pt = player.transform;
                        pt.position += Vector3.down * fallV * dt + pt.forward * 0.6f * dt;
                        player.cam.transform.rotation = Quaternion.Euler(camPitch, pt.eulerAngles.y, camRoll);
                        shake = Mathf.Max(shake, 0.25f);
                        if (pt.position.y < finO.y - 47.4f)
                        {
                            fadeA = 1f;
                            Sfx.Play("slam", 1f, 0.45f); Sfx.Play("slam", 1f, 0.3f);
                            shake = 0f;
                            Phase("black");
                        }
                    }
                    break;
                case "black":
                    fadeA = 1f;
                    if (phaseT > 4f)
                    {
                        SetFlag("finale_done");
                        player.noLaser = false; player.lockMove = false;
                        finPrompt = "";
                        state = "glitch";
                    }
                    return;
            }
            if (finPhase != "drop")
            {
                if (zipped || grabbed) finCage.position += Vector3.up * (grabbed ? cageV : 0.75f) * dt;
            }
            else finCage.position += Vector3.up * cageV * dt;
            // the flying vent cover
            if (finPhase != "burst" && finCover != null && coverV != Vector3.zero)
            {
                coverV.y -= 9.8f * dt;
                finCover.position += coverV * dt;
                finCover.Rotate(220f * dt, 90f * dt, 0, Space.Self);
                if (finCover.position.y < finO.y + 0.2f) { finCover.position = new Vector3(finCover.position.x, finO.y + 0.2f, finCover.position.z); coverV = Vector3.zero; Sfx.At("slam", finCover.position, 0.7f); }
            }
        }
        float phaseZip;
    }
}
