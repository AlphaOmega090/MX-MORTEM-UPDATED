// MX Mortem - MX unit AI: patrol their designated area, see/hear the player, chase, search; plus MX Sudden the wall crawler
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public class Enemy : MonoBehaviour
    {
        public string kind;
        public string state = "linger";     // linger, patrol, chase, search
        public RectInt home;
        public bool hasHome;
        public float stun, lost, wait = 1f, rage, swing, swingCd, talk = 5f, sawT = 99f;
        public bool lured, sawEnter, unleashed;
        public int knocks;
        public Vector3 target;
        List<Vector3Int> path = new List<Vector3Int>();   // (x, y, floor)
        [System.NonSerialized] public int dbgTicks, dbgPaths, dbgLastLen;
        public string PathInfo { get { return "ticks=" + dbgTicks + " sets=" + dbgPaths + " last=" + dbgLastLen + " " + path.Count + "/" + pi + (pi < path.Count ? " next=" + path[pi] : "") + " sleeping=" + sleeping + " stun=" + stun.ToString("0.0") + " enabled=" + enabled + " active=" + gameObject.activeInHierarchy; } }
        int pi;
        float repath, stuck;
        Vector3 lastPos;
        public Transform model, head;
        public OmegaRig rig;
        public MXFeet feet; // the real 3D Omega, if loaded
        float bob;
        Vector3 moveDir, dirVel;   // damped steering: 90-degree grid corners become arcs, not snaps
        Vector3 prevFacing;
        float leanV;               // smoothed body roll into the turn

        // MX Sudden
        public float stare, flee, hop = 2f;
        Renderer[] suddenEyes;      // collected once instead of scanning the head every frame
        float suddenEyeK = -1f;     // last stare bucket the eyes were posed for
        Vector3 perch;
        List<KeyValuePair<Vector3, Vector3>> perches;

        const int LOS_MASK = ~(1 << 2);
        public AudioSource cue;
        // security bots
        public string areaName = "";
        float sniffT, alarmCd;
        Vector3 heardPos;
        Renderer coreR;
        static Material coreIdleM, coreOnM, coreOffM;   // the three pulsing core states, built once
        // asleep in a pod in the MX Center at the start of the night
        public bool sleeping;
        float roarT, roarCd, curSpd, animSpd, spdVel, windT = -1f;
        float voiceT = 3f;   // SESSION QF2: seconds until this MX's next growl or breath
        MXProfile prof;
        float SmoothAnim(float real, float dt) { animSpd = Mathf.Lerp(animSpd, real, 1f - Mathf.Exp(-dt * 8f)); return animSpd < 0.05f ? 0f : animSpd; }

        // QF9: an MX on show at the start of the game is a statue: the Idle pose, no drift, no blink, no
        // head turn, until the chapter-0 cutscene ends or it gets close enough to notice the player.
        public bool frozen;

        // can it walk in a straight line from p to tile t? (lets it cut corners smoothly instead of zigzagging tile to tile)
        bool Straight(Vector3 p, Vector3Int w)
        {
            var lv = Level.I; var t = new Vector2Int(w.x, w.y); int fl = w.z; Vector3 q = MX.W(t);
            float len = MX.Flat(p, q); if (len > 14f) return false;
            Vector3 d = q - p; d.y = 0; if (len < 0.01f) return true; d /= len;
            Vector3 side = new Vector3(-d.z, 0, d.x) * 0.45f;   // keep its shoulders clear of corners
            for (float k = 0f; k <= len; k += 0.35f)
            {
                var c = p + d * k;
                if (!lv.Walk(MX.Tile(c), fl) || !lv.Walk(MX.Tile(c + side), fl) || !lv.Walk(MX.Tile(c - side), fl)) return false;
                if (lv.IsProp(MX.Tile(c)) || lv.IsProp(MX.Tile(c + side)) || lv.IsProp(MX.Tile(c - side))) return false;   // props are solid
                var ct = MX.Tile(c); if (fl == 0 && lv.dynBlock[ct.x, ct.y]) return false;
            }
            return true;
        }
        public float wakeT;
        public float grace = 6f;   // no spawn kills: a freshly spawned / woken MX can't catch you for a few seconds

        // Vellum, Alma-style: you survive her by not looking at her
        bool LookedAt()
        {
            if (P == null || P.cam == null) return false;
            var to = transform.position + Vector3.up * 1.5f - P.cam.transform.position;
            return Vector3.Angle(P.cam.transform.forward, to) < 42f && LOS(P.HeadPos());
        }
        public void VellumKill() { G.Die(kind, "Vellum caught you."); }

        void Kill(string k, string msg)
        {
            if (grace > 0f) return;
            if (k == "vellum" && G.VellumCatch(this)) return;   // she grabs you: the wiring game decides it
            G.Die(k, msg);
        }
        Vector2Int podTile;
        TextMesh zzz;
        readonly List<KeyValuePair<Renderer, Material>> eyes = new List<KeyValuePair<Renderer, Material>>();

        public void Sleep(Vector2Int pod, float wakeIn)
        {
            sleeping = true;
            wakeT = wakeIn;
            podTile = pod;
            state = "sleep";
            float top = Level.I.PodTop(pod);
            transform.position = MX.W(pod, top);
            transform.rotation = Quaternion.LookRotation(top > 0.5f ? Vector3.back : Level.I.FaceVec(pod));   // podiums face the visitors
            if (cue != null) cue.volume = 0f;
            eyes.Clear();
            foreach (var r in GetComponentsInChildren<Renderer>())
                if (r.gameObject.name == "eye")
                {
                    eyes.Add(new KeyValuePair<Renderer, Material>(r, r.sharedMaterial));
                    r.sharedMaterial = MX.Mat(new Color(0.08f, 0.08f, 0.1f), 0.3f);
                }
            zzz = MX.Text(transform, new Vector3(0.4f, 2.6f, 0), "z z z", new Color(0.75f, 0.85f, 1f), 0.035f);
            zzz.gameObject.AddComponent<Billboard>();
        }

        public void Wake(bool startled)
        {
            if (!sleeping) return;
            sleeping = false;
            grace = Mathf.Max(grace, 5f);
            foreach (var kv in eyes) if (kv.Key != null) kv.Key.sharedMaterial = kv.Value;
            eyes.Clear();
            if (zzz != null) Destroy(zzz.gameObject);
            if (cue != null) cue.volume = 0.9f;
            // climb out of the pod onto the floor
            var lv = Level.I;
            Vector2Int best = Pathfinder.NearestWalkable(podTile);
            foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                if (lv.Walkable(podTile + d) && !lv.IsProp(podTile + d)) { best = podTile + d; break; }
            transform.position = MX.W(best);
            path.Clear();
            state = "linger";
            wait = 0.5f;
            G.WakeNote(kind);
            Sfx.At("stinger", transform.position, startled ? 1f : 0.5f);
            if (startled)
            {
                SpeakR("You woke me up...");
                state = "chase";
                target = P.transform.position;
                lost = 3f;
            }
        }

        public static Enemy Spawn(string kind, Vector2Int tile, Transform parent, string area = null, bool leashed = true)
        {
            var go = new GameObject("MX_" + kind);
            go.transform.SetParent(parent, false);
            go.transform.position = MX.W(Pathfinder.NearestWalkable(tile));
            var e = go.AddComponent<Enemy>();
            e.kind = kind;
            // QF9: on show at the start of the game, every MX is a statue until the return cutscene ends
            e.frozen = Game.I != null && Game.I.chapter == 0;
            e.target = go.transform.position;
            e.lastPos = go.transform.position;
            e.prevFacing = go.transform.forward;
            e.model = new GameObject("body").transform;
            e.model.SetParent(go.transform, false);
            e.head = MXModel.Build(kind, e.model, kind == "pup" ? 1.1f : 1f, null);
            e.rig = e.model.GetComponentInChildren<OmegaRig>();
            e.prof = MXProfile.For(kind);
            if (e.rig != null) e.rig.headSmooth = e.prof.headSmooth;
            if (e.rig != null) { var ft = e.rig.gameObject.AddComponent<MXFeet>(); ft.rig = e.rig; ft.who = kind; e.feet = ft; }
            MX.SetLayer(go, 2);
            string an = area;
            if (string.IsNullOrEmpty(an) && MX.HOME_OF.ContainsKey(kind)) an = MX.HOME_OF[kind];
            if (leashed && !string.IsNullOrEmpty(an))
            {
                var r = MX.Area(an);
                if (r.width > 0) { e.home = r; e.hasHome = true; }
            }
            if (kind == "sudden" && !e.hasHome)
            {
                var t = MX.Tile(go.transform.position);
                e.home = new RectInt(t.x - 10, t.y - 10, 20, 20);
                e.hasHome = true;
            }
            e.wait = Random.Range(0.5f, 2.5f);
            if (kind == "allas" && e.rig == null) MXModel.Corrupt(e.model);   // the real model already has her look
            if (kind == "secbot")
            {
                e.areaName = string.IsNullOrEmpty(an) ? "" : an;
                foreach (var r in e.GetComponentsInChildren<Renderer>()) if (r.gameObject.name == "core") e.coreR = r;
            }
            if (kind == "guard")
            {
                // guards carry flashlights
                var fl = new GameObject("guard_light");
                fl.transform.SetParent(go.transform, false);
                fl.transform.localPosition = new Vector3(0.3f, 1.4f, 0.4f);
                fl.transform.localRotation = Quaternion.Euler(12f, 0, 0);
                var l = fl.AddComponent<Light>();
                l.type = LightType.Spot;
                l.range = 14f;
                l.spotAngle = 45f;
                l.intensity = 3f;
                l.color = new Color(1f, 0.95f, 0.8f);
                l.shadows = LightShadows.None;
            }
            // listen: every MX makes its own looping sound, louder the closer it is
            var src = go.AddComponent<AudioSource>();
            src.clip = Sfx.Cue(kind);
            src.pitch = Sfx.CuePitch(kind);   // QF4: the cue is built from recordings; the MX's own pitch lives here
            src.loop = true;
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 2f;
            src.maxDistance = 26f;
            src.volume = 0.9f;
            src.dopplerLevel = 0f;
            src.mute = Sfx.muted;
            if (src.clip != null) src.time = Random.Range(0f, src.clip.length * 0.9f);
            src.Play();
            e.cue = src;
            return e;
        }

        Game G { get { return Game.I; } }
        Player P { get { return Game.I.player; } }

        public float Dist()
        {
            // standing on a crate or machine doesn't make you safe: MXs reach up and grab you
            float dy = P.transform.position.y - transform.position.y;
            var lv = Level.I;
            if (lv != null && lv.W != 0 && lv.FloorAt(transform.position) != lv.FloorAt(P.transform.position))
            {
                // one of you is up on a deck: the deck is between you, so no reaching through it
                float fd = MX.Flat(transform.position, P.transform.position);
                return Mathf.Sqrt(fd * fd + dy * dy);
            }
            if (Mathf.Abs(dy) > 2.6f) { float fl = MX.Flat(transform.position, P.transform.position); return Mathf.Sqrt(fl * fl + dy * dy); }   // a floor apart: no grabbing through the deck
            float up = Mathf.Clamp(dy - 0.3f, 0f, 1.4f);
            return Mathf.Max(0f, MX.Flat(transform.position, P.transform.position) - up);
        }

        public bool LOS(Vector3 to)
        {
            Vector3 a = transform.position + Vector3.up * 1.5f;
            Vector3 d = to - a;
            return !Physics.Raycast(a, d.normalized, d.magnitude - 0.2f, LOS_MASK, QueryTriggerInteraction.Ignore);
        }

        // ---------------------------------------------------------------- per-frame update (called by Game while playing)
        public void Tick(float dt)
        {
            dbgTicks++;
            if (frozen)
            {
                if (rig != null) { rig.frozen = true; rig.asleep = true; }
                if (head != null) head.localRotation = Quaternion.identity;
                // released the moment it notices: close, awake and not hiding
                // QF9: released when the chapter-0 cutscene ends (Game clears it), when the chase starts, or
                // when the player walks into its own sight range - not a hard-coded 7 m that could never fire.
                bool near = P != null && !P.hidden && G.state != "cutscene" && G.state != "intro" && G.state != "boot" &&
                            Vector3.Distance(transform.position, P.transform.position) < (kind == "omega" ? 30f : 12.5f);
                if (near || G.chaseMode || G.chapter != 0) frozen = false;
                else return;
            }
            if (rig != null) rig.frozen = false;
            if (rig != null) { rig.asleep = sleeping; rig.stunned = stun > 0f; rig.friendly = G.MXsDormant; }
            if (G.MXsDormant) { grace = 6f; return; }   // nobody is switched on until the memory game on the stage is beaten
            grace -= dt;
            if (cue != null) cue.mute = Sfx.muted;
            if (sleeping)
            {
                wakeT -= dt;
                if (zzz != null) zzz.transform.localPosition = new Vector3(0.4f, 2.6f + Mathf.Repeat(Time.time * 0.4f, 0.6f), 0);
                float sd = Dist();
                bool noisy = sd < 4.2f && !P.sneaking && P.cc.velocity.sqrMagnitude > 0.5f;
                if ((wakeT <= 0f && sd > 7f) || noisy || sd < 1.7f) Wake(noisy || sd < 1.7f);   // they don't wake up on their own right next to you
                return;
            }
            if (kind == "sudden") { TickSudden(dt); return; }
            if (kind == "secbot") { TickSecBot(dt); return; }
            if (kind == "hush" && stun <= 0f) { TickStalker(dt); return; }
            sawT += dt;
            if (stun > 0f)
            {
                stun -= dt;
                if (stun <= 0f && state != "chase") { state = "linger"; wait = 0.3f; }
                Animate(0f, dt);
                return;
            }
            if (false && kind == "vellum" && G.TickVellum(this, dt))
            {
                roarT = 0f;
                curSpd = 0f;
                Animate(0f, dt);
                return;
            }
            float dist = Dist();
            bool concealed = P.hidden || G.InSteam();
            Vector3 ph = P.HeadPos();
            bool sees = false;
            switch (kind)
            {
                case "omega":
                    sees = !concealed && dist < 30f && LOS(ph);   // Omega spots you from across the room, then stops, turns and roars before he runs
                    if (G.chaseMode)
                    {
                        var lead = G.AllasUnit();
                        if (lead == null || G.allasCallT > 0f) sees = !P.hidden;
                        else if (!sees)
                        {
                            // Omega stays at Allas's side until she finds you and calls him
                            state = "chase";
                            target = lead.transform.position;
                            lost = 1f;
                        }
                    }
                    break;
                case "snicker": sees = !P.hidden && dist < 10f; break;
                case "kabob": sees = !concealed && dist < 10.8f && LOS(ph); break;
                case "pup": sees = !concealed && dist < 7f && LOS(ph); break;
                case "aagar": sees = G.noiseRadius > 0f && dist < G.noiseRadius; break;
                case "vellum": sees = !P.hidden && ((G.noiseRadius > 0f && dist < G.noiseRadius * 1.15f) || (dist < 18f && LOS(ph) && LookedAt())); break;   // she hears you, and sees you the moment you look at her
                case "hush": sees = !concealed && dist < 12.5f && LOS(ph); break;
                case "tick": sees = P.FlashOn() && !P.hidden && dist < 15.8f && LOS(ph); break;
                case "echo": sees = false; break;
                case "guard": sees = !concealed && dist < 13.8f && LOS(ph); break;
                case "allas": sees = !P.hidden && dist < 15f && LOS(ph); break;
                default: sees = !concealed && dist < 13.3f && LOS(ph); break;
            }
            // designated areas: don't follow the player far from home
            if (hasHome && !unleashed && !G.chaseMode)
            {
                if (!MX.InRect(home, MX.Tile(P.transform.position), 2))
                {
                    sees = false;
                    if (state == "chase" && !lured) lost = Mathf.Min(lost, 0.6f);
                }
            }
            // the MX mask fools most units unless you run or bump into them
            if (P.maskOn && sees && System.Array.IndexOf(MX.SEE_THROUGH_MASKS, kind) < 0)
                if (kind == "pup" || !(P.sprinting || dist < 1.9f)) sees = false;   // pups are fully fooled: they take you for one of the MXs
            if (P.maskOn && kind == "pup" && state == "chase" && !lured) lost = Mathf.Min(lost, 0.3f);
            // hunting (Exceller after the wiring): he always knows where you are, unless you hide or throw the Squeaky Bone
            if (hunter && !P.hidden)
            {
                var hl = G.LureFor(this);
                sees = !(hl != null && hl.kind == "bone");
            }
            // the shut office door keeps everything outside out
            if (sees && G.officeShut && G.InOffice()) sees = false;

            if (sees)
            {
                lured = false;
                sawT = 0f;
            }
            else
            {
                var lr = G.LureFor(this);
                if (lr != null)
                {
                    state = "chase";
                    target = lr.pos;
                    lost = 1.5f;
                    lured = true;
                }
            }
            if (kind == "echo" && !P.hidden)
            {
                var tp = G.TrailPoint(7f);
                if (tp.HasValue) { target = tp.Value; state = "chase"; lost = 2f; }
            }
            if (kind == "kabob") rage = sees ? Mathf.Min(100f, rage + 40f * dt) : Mathf.Max(0f, rage - 15f * dt);

            bool wasChasing = state == "chase";
            if (sees)
            {
                state = "chase";
                target = P.transform.position;
                lost = 4f;
                if (kind == "allas")
                {
                    if (G.allasCallT <= 0f) { G.Speak("allas", "OMEGA! HE'S HERE!"); Sfx.Play("stinger", 0.6f); }
                    G.allasCallT = 8f;
                }
                if (kind == "omega" || kind == "teacher" || kind == "allas")
                    foreach (var o in G.enemies)
                        if (o != null && ((o.kind == "pup" && !P.maskOn) || (kind == "allas" && o.kind == "omega")) && o.stun <= 0f) { o.state = "chase"; o.target = target; o.lost = 4f; }
            }
            else if (state == "chase")
            {
                // you went up (or down) a floor: they keep coming, round by the stairs, for much longer
                bool otherFloor = Level.I.FloorAt(target) != Level.I.FloorAt(transform.position);
                lost -= otherFloor ? dt * 0.3f : dt;
                if (lost <= 0f || (!otherFloor && MX.Flat(transform.position, target) < 0.8f)) StartSearch();
            }
            if (state == "chase" && !wasChasing)
            {
                if (!MXVoice.HasLines(kind)) SpeakR(MXData.Line(kind, "spot"));
                MXVoice.MX(this, "spot");      // QF4: the recorded line for the same beat
                Sfx.At("stinger", transform.position, 0.4f);
                // the head start: they stop, turn to you and ROAR before they come running
                if (!G.chaseMode && roarCd <= 0f && kind != "pup") { roarT = kind == "omega" ? 1.8f : 1.4f; roarCd = 12f; Sfx.At(kind, transform.position, 1f); }
            }
            talk -= dt;
            if (state == "chase" && wasChasing && dist < 40f) MXVoice.MX(this, "chase");   // keeps talking while it hunts you
            if (talk <= 0f)
            {
                talk = Random.Range(7f, 12f);
                if (dist < 15f && !MXVoice.HasLines(kind)) SpeakR(MXData.Line(kind, "idle"));
                if (dist < 30f) MXVoice.MX(this, "wander");   // QF4: the wandering recording, on its own 9-15 s clock
            }

            // teacher's stick
            if (kind == "teacher")
            {
                swingCd = Mathf.Max(0f, swingCd - dt);
                if (swing > 0f)
                {
                    swing -= dt;
                    if (swing <= 0f)
                    {
                        if (!P.hidden && dist < 2.6f && LOS(ph)) { Sfx.Play("slam", 1f); Kill(kind, "Omega 030 caught you with the teaching stick."); }
                        else { Sfx.At("whoosh", transform.position, 0.6f); swingCd = 1.4f; }
                    }
                    Animate(0f, dt);
                    return;
                }
                if (state == "chase" && swingCd <= 0f && dist < 2.4f && !P.hidden && LOS(ph))
                {
                    swing = 0.55f;
                    Sfx.At("whoosh", transform.position, 0.8f);
                    G.Speak("teacher", MXData.Line("teacher", "swing"));
                    return;
                }
            }

            // states
            if (state == "linger")
            {
                wait -= dt;
                if (wait <= 0f) PickPatrol();
            }
            else if (state == "search")
            {
                wait -= dt;
                transform.Rotate(0, 90f * dt, 0);
                if (wait <= 0f) PickPatrol();
            }
            else if (state == "chase")
            {
                repath -= dt;
                if (repath <= 0f || path.Count == 0)
                {
                    repath = 0.4f;
                    SetPath(MX.Tile(target));
                }
            }

            float spd = Speed(state == "chase", dist);
            roarCd -= dt;
            // SESSION QF2: idle and patrol vocals - a growl now and then, breathing between them, in 3D,
            // pitched per MX (big ones low, the pups high). Silent while it is asleep or out of earshot.
            voiceT -= dt;
            if (voiceT <= 0f)
            {
                voiceT = Random.Range(4f, 9f) * (state == "chase" ? 0.6f : 1f);
                if (!sleeping && Dist() < 18f) MXAudio.Voice(kind, transform.position + Vector3.up * 1.5f, Random.value < 0.4f);
            }
            if (roarT > 0f)
            {
                roarT -= dt;
                spd = 0f;
                Vector3 tl = P.transform.position - transform.position; tl.y = 0;
                if (tl.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(tl), dt * 6f);
                curSpd = 0f;
                Animate(SmoothAnim(0f, dt), dt);
                return;
            }
            // speed eases in and out with the MX's own weight (frame-rate independent)
            curSpd = Mathf.SmoothDamp(curSpd, spd, ref spdVel, spd > curSpd ? prof.accelTime : prof.accelTime * 0.6f);
            Vector3 before = transform.position;
            Move(curSpd, dt);
            float real = dt > 0f ? MX.Flat(transform.position, before) / dt : 0f;      // what it ACTUALLY moved: no walking on the spot
            Animate(SmoothAnim(real, dt), dt);
            // stuck check (Omega glued to his podium, staring): no real movement for 6 s while awake and not grabbing -> step off onto open floor
            if (real < 0.06f && state != "chase" && windT < 0f) stuckT += dt; else if (real > 0.3f || state == "chase") stuckT = 0f;
            if (stuckT > 6f)
            {
                stuckT = 0f;
                var lvl = Level.I; var me0 = MX.Tile(transform.position); var pt0 = MX.Tile(P.transform.position);
                Vector2Int bestT = me0; float bestD = float.MaxValue;
                for (int r = 1; r <= 5 && bestD == float.MaxValue; r++)
                    for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++)
                    {
                        var c = me0 + new Vector2Int(dx, dy);
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != r || !lvl.Walkable(c) || lvl.IsProp(c)) continue;
                        float d = Vector2Int.Distance(c, pt0);
                        if (d < bestD) { bestD = d; bestT = c; }
                    }
                if (bestT != me0) transform.position = MX.W(bestT);
                path.Clear(); PickPatrol();
            }

            // caught
            // the grab: a short wind-up first (it coils, you can still dodge), then it lunges
            bool canGrab = !P.hidden && !(kind == "pup" && P.maskOn) && !(G.officeShut && G.InOffice() && !LOS(P.HeadPos())) &&
                (kind != "vellum" || G.VellumMayGrab(this));
            if (windT < 0f && canGrab && dist < 1.6f && state == "chase") { windT = prof.windup; if (rig != null) rig.Once("Roar", 2f, prof.windup); }
            if (windT >= 0f)
            {
                windT -= dt;
                // QF12: touching it mid wind-up is fatal - you cannot run through an MX
                if (windT >= 0f && canGrab && dist < 1.0f && state == "chase") Kill(kind, kind == "vellum" ? "Vellum heard you." : null);
                if (windT < 0f)
                {
                    if (canGrab && dist < 2.1f) Kill(kind, kind == "vellum" ? "Vellum heard you." : null);
                    windT = -1f;
                }
            }
            else if (canGrab && dist < 1.0f) Kill(kind, kind == "vellum" ? "Vellum heard you." : null);   // ran straight into it
            if (P.hidden && sawEnter && state == "chase" && MX.Flat(transform.position, P.transform.position) < 1.6f)
                Kill(kind, MXData.Name(kind) + " saw you hide and pulled you out of the locker.");
        }

        float Speed(bool chasing, float dist)
        {
            const float k = 0.03f; // 2D pixels/second -> metres/second
            float s = 70f;
            switch (kind)
            {
                case "omega":
                    s = chasing ? 135f : (creep ? 42f : 70f);
                    if (G.chaseMode) s = dist > 16f ? 235f : (dist > 12f ? 190f : 150f);
                    break;
                case "snicker": s = chasing ? 150f : 60f; break;
                case "kabob": s = chasing ? (rage >= 100f ? 250f : 120f) : 60f; break;
                case "aagar": s = chasing ? 170f : 55f; break;
                case "pup": s = chasing ? 150f : 90f; break;
                case "hush": s = chasing ? 190f : 80f; break;
                case "tick": s = chasing ? 175f : 100f; break;
                case "x": s = chasing ? 140f : 70f; break;
                case "echo": s = chasing ? 165f : 70f; break;
                case "teacher": s = chasing ? 135f : (creep ? 42f : 70f); break;
                case "exceller": s = chasing ? 160f : 55f; break;
                case "guard": s = chasing ? 165f : 75f; break;
                case "allas": s = chasing ? 200f : 90f; break;
                case "vellum": s = chasing ? (LookedAt() ? 215f : 95f) : 60f; break;   // she rushes while you stare, creeps while you look away
            }
            return s * k;
        }

        public void StartSearch()
        {
            state = "search";
            wait = Random.Range(1.6f, 3f);
            path.Clear();
        }

        public bool hunter; bool creep; float stuckT;
        public void ForceChase(float lostT)
        {
            if (sleeping) Wake(true);
            state = "chase";
            target = P.transform.position;
            lost = lostT;
            stun = 0f;
            unleashed = true;
        }

        public void PickPatrol()
        {
            Vector2Int goal;
            var me = MX.Tile(transform.position);
            creep = false;
            // Omega 090 and Omega 030 drift towards you, slowly and never in a straight line: an offset
            // wander that reads as patrolling, with no roar, no alert and nothing that says they are looking for you
            if ((kind == "omega" || kind == "teacher") && !sleeping && !frozen && !G.chaseMode && G.state == "play" && P != null && !P.hidden && Random.value < 0.75f)
            {
                var pt = MX.Tile(P.transform.position);
                float gap = Vector2Int.Distance(me, pt);
                if (gap > 14f)
                {
                    var mid = new Vector2Int(Mathf.RoundToInt(Mathf.Lerp(me.x, pt.x, 0.35f)), Mathf.RoundToInt(Mathf.Lerp(me.y, pt.y, 0.35f)));
                    var cg = Pathfinder.RandomIn(new RectInt(mid.x - 5, mid.y - 5, 10, 10));
                    if (cg != me && Vector2Int.Distance(cg, pt) > 10f)
                    {
                        creep = true; SetPath(cg); target = MX.W(cg);
                        state = path.Count > 0 ? "patrol" : "linger"; wait = Random.Range(2f, 5f);
                        return;
                    }
                }
            }
            if (hasHome && !unleashed) goal = Pathfinder.RandomIn(home);
            else
            {
                // wander to another room; pups like to follow Omega around
                Enemy omega = null;
                if (kind == "pup") foreach (var o in G.enemies) if (o != null && o.kind == "omega") omega = o;
                if (omega != null && Random.value < 0.4f) goal = MX.Tile(omega.transform.position);
                else
                {
                    var zones = J.L(MXData.Map["zones"]);
                    var z = J.L(zones[Random.Range(0, zones.Count)]);
                    var r = J.L(J.L(z[0])[0]);
                    goal = Pathfinder.RandomIn(new RectInt(J.I(r[0]), J.I(r[1]), J.I(r[2]), J.I(r[3])));
                }
            }
            if (goal == me) { state = "linger"; wait = 1f; return; }
            SetPath(goal);
            target = MX.W(goal);
            state = path.Count > 0 ? "patrol" : "linger";
            wait = 1f;
        }

        public void SendTo(Vector2Int goal)
        {
            SetPath(goal);
            target = MX.W(goal);
            state = "patrol";
        }

        void SetPath(Vector2Int goal)
        {
            var lv = Level.I;
            int myF = lv.FloorAt(transform.position);
            if (pi < path.Count && path[pi].z != myF)
            {
                // half-way up or down a flight: finish it first - but if we are standing flat on a floor
                // (knocked off a stair, woken, dropped off a deck) that old flight is worthless:
                // returning here for ever would leave it standing still with a stale path
                var mt = MX.Tile(transform.position);
                bool flat = Mathf.Abs(transform.position.y - lv.FloorY(mt, 0)) < 0.5f
                            || (lv.OnDeck(mt) && Mathf.Abs(transform.position.y - lv.FloorY(mt, 1)) < 0.5f);
                if (!flat) return;
            }
            int gF = goal == MX.Tile(target) ? lv.FloorAt(target) : 0;
            // SESSION QF: plan around props. Routes used to run straight through crates and machines,
            // which is how Allas ended up inside the decor for 62 frames of one chase.
            Pathfinder.avoidProps = true;
            path = Pathfinder.Find(MX.Tile(transform.position), myF, goal, gF);
            Pathfinder.avoidProps = false;
            pi = 0; dbgPaths++; dbgLastLen = path.Count;
        }

        void Move(float spd, float dt)
        {
            if (state == "linger" || state == "search") return;
            Vector3 p = transform.position;
            Vector3 dest;
            var lvl = Level.I;
            int myF = lvl.FloorAt(p);
            // skip waypoints it can see past (never across a change of floor: the stairs are walked)
            while (pi + 1 < path.Count && path[pi].z == myF && path[pi + 1].z == myF && Straight(p, path[pi + 1])) pi++;
            if (pi < path.Count) { var w = path[pi]; var wt = new Vector2Int(w.x, w.y); dest = MX.W(wt, lvl.FloorY(wt, w.z)); }
            else if (state == "chase")
            {
                // no path (behind a locked door?): only walk straight at the target when it's right there
                if (MX.Flat(p, target) < 2.5f && lvl.FloorAt(target) == myF && LOS(target + Vector3.up) && !lvl.IsVent(MX.Tile(target))) dest = target;
                else { repath = Mathf.Min(repath, 0.25f); return; }
            }
            else { state = "linger"; wait = Random.Range(1.5f, 4f); return; }
            if (state == "chase" && pi >= path.Count - 1 && lvl.FloorAt(target) == myF && lvl.Walk(MX.Tile(target), myF)) dest = target;
            float wantY = dest.y;
            bool climbs = kind != "sudden" && (wantY > 0.05f || p.y > 0.05f);   // on or onto a deck: follow its height
            Vector3 d = dest - p;
            d.y = 0f;
            float ml = d.magnitude;
            if (ml < 0.25f) { pi++; return; }
            // ease off approaching a waypoint: a 6 m/s MX could not turn a grid corner at full tilt
            // and cut through the wall on the far side
            if (ml < 1.4f) spd *= Mathf.Lerp(0.5f, 1f, ml / 1.4f);
            Vector3 wantDir = d / ml;
            // Damped steering: grid waypoints no longer snap the heading 90 degrees. Heavy MXs
            // swing their weight round slowly, skittery ones turn almost immediately.
            float steer = Mathf.Lerp(0.30f, 0.07f, Mathf.Clamp01(prof.turnRate / 620f));
            if (moveDir.sqrMagnitude < 0.01f) moveDir = wantDir;
            moveDir = Vector3.SmoothDamp(moveDir, wantDir, ref dirVel, steer, Mathf.Infinity, dt);
            moveDir.y = 0f;
            if (moveDir.sqrMagnitude < 0.0001f) moveDir = wantDir; else moveDir.Normalize();
            Vector3 step = moveDir * Mathf.Min(spd * dt, ml);
            // never walk into a tile that has just been shut (the office shutter, puzzle doors, chase gates):
            // the path was planned while it was open, so stop and plan again
            var cur = MX.Tile(p);
            var ahead = MX.Tile(p + d / ml * 0.7f);
            if (myF == 0 && !(pi < path.Count && path[pi].z != myF) && ahead != cur && Level.I.InB(ahead) && Level.I.dynBlock[ahead.x, ahead.y]) { path.Clear(); pi = 0; repath = 0f; return; }
            Vector3 np = p + step;
            // SESSION QF: never step into a wall or a prop. Slide along whichever axis stays clear (the
            // steering arc can overshoot a corner); if both are blocked, stop and re-plan the route.
            if (kind != "sudden" && state != "search")
            {
                if (Solid(np, cur))
                {
                    Vector3 sx = p + new Vector3(step.x, 0f, 0f), sz = p + new Vector3(0f, 0f, step.z);
                    if (Mathf.Abs(step.x) > 1e-4f && !Solid(sx, cur)) np = sx;
                    else if (Mathf.Abs(step.z) > 1e-4f && !Solid(sz, cur)) np = sz;
                    else { path.Clear(); pi = 0; repath = 0f; return; }
                }
            }
            if (climbs) np.y = ml > 0.001f ? Mathf.Lerp(p.y, wantY, Mathf.Clamp01(step.magnitude / ml)) : wantY;
            transform.position = np;
            Quaternion want = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, prof.turnRate * (state == "chase" ? 1f : 0.6f) * dt);   // a steady turn, never a snap
            stuck += dt;
            if (stuck > 1.5f)
            {
                if (Vector3.Distance(transform.position, lastPos) < 0.3f) { if (state == "chase") repath = 0f; else PickPatrol(); }
                stuck = 0f;
                lastPos = transform.position;
            }
        }

        // is this spot inside a wall or a prop the MX is not already standing in?
        bool Solid(Vector3 pos, Vector2Int cur)
        {
            var t = MX.Tile(pos);
            if (t == cur || !Level.I.InB(t)) return false;
            return Level.I.IsWall(t) || Level.I.IsProp(t);
        }

        float stepT;
        void SpeakR(string line) { if (rig != null) rig.Talk(1.6f); G.Speak(kind, line); }

        void Animate(float spd, float dt)
        {
            // the visual body rolls slightly into the turn while the collider stays upright
            if (model != null && dt > 0f)
            {
                float rate = Vector3.SignedAngle(prevFacing, transform.forward, Vector3.up) / dt;
                float wantLean = Mathf.Clamp(-rate * 0.045f, -8f, 8f);
                leanV = Mathf.Lerp(leanV, wantLean, 1f - Mathf.Exp(-dt * 6f));
                model.localRotation = Quaternion.Euler(0f, 0f, leanV);
                prevFacing = transform.forward;
            }
            if (rig != null)
            {
                // real animations instead of the placeholder bobbing
                if (kind == "aagar") { rig.reaching = state == "chase" && Dist() < 18f; rig.reachTarget = P.HeadPos(); }
                rig.Drive(spd, state, dt);
                if (spd > 0.1f)
                {
                    stepT -= dt * spd;
                    if (stepT <= 0f)
                    {
                        stepT = 1.1f;
                        if (Dist() < 14f) MXAudio.MxStep(kind, transform.position, spd * 0.25f);
                        if (Random.value < 0.18f && Dist() < 10f) MXAudio.Servo(kind, transform.position + Vector3.up);
                    }
                }
                return;
            }
            float moveK = Mathf.Clamp01(spd / 3f);
            if (kind == "secbot")
            {
                bob += dt * 1.6f;   // hovers: a slow float, leaning a little into its movement
                model.localPosition = new Vector3(0, Mathf.Sin(bob) * 0.04f, 0);
                model.localRotation = Quaternion.Euler(8f * moveK, 0, 0);
            }
            else
            {
                bob += dt * (2f + spd * 3.2f);
                model.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(bob)) * 0.035f * moveK, 0);
                model.localRotation = Quaternion.Euler(Mathf.Sin(bob * 2f) * 2f * moveK, 0, Mathf.Sin(bob) * 1.2f * moveK);
            }
            if (head != null && state == "search") head.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 2f) * 50f, 0);
            else if (head != null) head.localRotation = Quaternion.identity;
            if (kind == "teacher" && swing > 0f) model.localRotation = Quaternion.Euler(-15f, 0, 0);
            if (spd > 0.1f)
            {
                stepT -= dt * spd;
                if (stepT <= 0f)
                {
                    stepT = 1.1f;
                    if (kind == "exceller") { Sfx.At("stomp", transform.position, 1f); if (Dist() < 14f) G.Shake(state == "chase" ? 0.25f : 0.1f); }
                    else if (Dist() < 14f) MXAudio.MxStep(kind, transform.position, spd * 0.25f);
                }
            }
        }

        // ---------------------------------------------------------------- MX Sudden: clings to walls and ceilings and watches
        void BuildPerches()
        {
            perches = new List<KeyValuePair<Vector3, Vector3>>();
            var lv = Level.I;
            for (int y = home.y; y < home.y + home.height; y++)
                for (int x = home.x; x < home.x + home.width; x++)
                {
                    var t = new Vector2Int(x, y);
                    // over the sludge (or anything else nobody can walk on) Sudden hangs from the ceiling
                    if (!lv.Walkable(t) && !lv.IsWall(t) && lv.dynBlock[x, y] && (x + y) % 3 == 0)
                    { perches.Add(new KeyValuePair<Vector3, Vector3>(MX.W(t, lv.Ceil(t) - 0.5f), Vector3.up)); continue; }
                    if (!lv.Walkable(t)) continue;
                    foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    {
                        if (!lv.IsWall(t + d)) continue;
                        Vector3 wallDir = new Vector3(d.x, 0, -d.y);
                        Vector3 pos = MX.W(t, Random.value < 0.35f ? lv.Ceil(t) - 0.4f : 2.3f) + wallDir * (MX.S * 0.5f - 0.35f);
                        perches.Add(new KeyValuePair<Vector3, Vector3>(pos, wallDir));
                        break;
                    }
                }
            if (perches.Count == 0) perches.Add(new KeyValuePair<Vector3, Vector3>(transform.position + Vector3.up * 2.3f, Vector3.forward));
            var first = perches[Random.Range(0, perches.Count)];
            perch = first.Key;
            perchDir = first.Value;
            transform.position = perch;
            Face(first.Value);
        }

        void Face(Vector3 wallDir)
        {
            // back against the wall, looking into the room, tilted like it's hanging on
            if (wallDir.y > 0.5f) { transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Quaternion.Euler(180f, 0, 0); return; }   // upside down on the ceiling
            transform.rotation = Quaternion.LookRotation(-wallDir) * Quaternion.Euler(-35f, 0, 0);
        }

        // Sudden never goes through walls: he only moves to perches he can reach under the ceiling of the room he's in,
        // and crawls there up the wall, across the ceiling and back down, facing the way he's crawling
        readonly List<Vector3> crawl = new List<Vector3>();
        Vector3 perchDir = Vector3.forward, fromDir = Vector3.forward;
        bool perched = true;

        bool Reach(Vector3 to)
        {
            var lv = Level.I;
            Vector3 a = transform.position, b = to;
            float len = MX.Flat(a, b);
            int n = Mathf.Max(2, Mathf.CeilToInt(len / 0.4f));
            for (int i = 0; i <= n; i++)
            {
                var p = Vector3.Lerp(a, b, i / (float)n);
                var t = MX.Tile(p);
                if (lv.IsWall(t) && !lv.IsProp(t)) return false;
            }
            return true;
        }

        void SetPerch(KeyValuePair<Vector3, Vector3> pk)
        {
            var lv = Level.I;
            float ceil = Mathf.Min(lv.Ceil(MX.Tile(transform.position)), lv.Ceil(MX.Tile(pk.Key))) - 0.45f;
            crawl.Clear();
            if (MX.Flat(transform.position, pk.Key) > 1.5f)
            {
                crawl.Add(new Vector3(transform.position.x, Mathf.Max(ceil, transform.position.y), transform.position.z));
                crawl.Add(new Vector3(pk.Key.x, Mathf.Max(ceil, pk.Key.y), pk.Key.z));
            }
            crawl.Add(pk.Key);
            perch = pk.Key;
            fromDir = perchDir;
            perchDir = pk.Value;
            perched = false;
        }

        void SuddenCrawl(float spd, float dt)
        {
            if (perched || crawl.Count == 0) return;
            Vector3 to = crawl[0] - transform.position;
            float step = spd * dt;
            if (to.magnitude <= step) { transform.position = crawl[0]; crawl.RemoveAt(0); }
            else transform.position += to.normalized * step;
            if (crawl.Count == 0) { perched = true; Face(perchDir); return; }
            // on the ceiling he hangs upside down and faces where he's going; going up or down a wall he faces the wall
            Vector3 flat = to; flat.y = 0;
            bool onCeil = Mathf.Abs(to.y) < 0.2f && flat.sqrMagnitude > 0.01f;
            Quaternion want = onCeil ? Quaternion.LookRotation(flat) * Quaternion.Euler(0, 0, 180f)
                                     : (to.y > 0 ? WallClimb(Vector3.up, fromDir) : WallClimb(Vector3.down, perchDir));
            transform.rotation = Quaternion.Slerp(transform.rotation, want, dt * 10f);
        }

        static Quaternion WallClimb(Vector3 dir, Vector3 wall)
        {
            if (Mathf.Abs(wall.y) > 0.5f || wall.sqrMagnitude < 0.01f) wall = Vector3.forward;
            return Quaternion.LookRotation(dir, -wall);   // belly to the wall, head toward where he's climbing
        }

        void TickSudden(float dt)
        {
            if (perches == null) BuildPerches();
            float dist = Vector3.Distance(transform.position, P.HeadPos());
            bool nearHome = MX.InRect(home, MX.Tile(P.transform.position), 4);
            float spd = flee > 0f ? 9f : 3.5f;
            SuddenCrawl(spd, dt);
            flee = Mathf.Max(0f, flee - dt);
            bool watching = nearHome && !P.hidden && dist < 17.5f && LOS(P.HeadPos());
            bool lit = P.LightsUp(transform.position + Vector3.up * 0.6f, 18f) && LOS(P.HeadPos());
            // eyes widen and redden with the stare
            if (head != null)
            {
                if (suddenEyes == null)
                {
                    var found = new List<Renderer>();
                    foreach (Transform c in head) if (c.name == "eye") { var r = c.GetComponent<Renderer>(); if (r != null) found.Add(r); }
                    suddenEyes = found.ToArray();
                }
                float k = Mathf.Round(stare / 10f) / 10f;   // stare moves in tenths, so the eyes only re-pose when it does
                if (suddenEyes.Length > 0 && !Mathf.Approximately(k, suddenEyeK))
                {
                    suddenEyeK = k;
                    var eyeMat = MX.Mat(Color.Lerp(new Color(0.95f, 0.95f, 0.85f), new Color(1f, 0.1f, 0.1f), k), 0.5f, 3f);
                    var eyeScale = Vector3.one * (0.1f + 0.14f * k);
                    foreach (var r in suddenEyes) if (r != null) { r.transform.localScale = eyeScale; r.sharedMaterial = eyeMat; }
                }
            }
            if (lit && stare > 4f)
            {
                stare = Mathf.Max(0f, stare - 60f);
                flee = 2f;
                Sfx.At("whoosh", transform.position, 1f);
                G.Speak("sudden", MXData.Line("sudden", "flee"));
                var far = perches.FindAll(pp => Vector3.Distance(pp.Key, P.transform.position) > 14f && Reach(pp.Key));
                if (far.Count > 0)
                {
                    var pk = far[Random.Range(0, far.Count)];
                    SetPerch(pk);
                }
                hop = 4f;
                return;
            }
            if (watching && flee <= 0f)
            {
                float rate = P.maskOn ? 9f : 13f;
                if (dist < 6.5f) rate *= 1.8f;
                stare = Mathf.Min(100f, stare + rate * dt);
            }
            else stare = Mathf.Max(0f, stare - 6f * dt);
            if (stare >= 100f)
            {
                stare = 0f;
                Kill("sudden", "Sudden dropped from the ceiling.");
                return;
            }
            hop -= dt;
            if (hop <= 0f && flee <= 0f)
            {
                hop = Random.Range(2.5f, 4.5f);
                KeyValuePair<Vector3, Vector3> best = default(KeyValuePair<Vector3, Vector3>);
                bool found = false;
                float bd = 1e9f;
                for (int i = 0; i < 14; i++)
                {
                    var pc = perches[Random.Range(0, perches.Count)];
                    if (!Reach(pc.Key)) continue;
                    float pd = MX.Flat(pc.Key, P.transform.position);
                    if (nearHome)
                    {
                        if (pd < 4.5f) continue;
                        if (pd < bd && Vector3.Distance(pc.Key, transform.position) < 15f) { bd = pd; best = pc; found = true; }
                    }
                    else { best = pc; found = true; break; }
                }
                if (found)
                {
                    SetPerch(best);
                    if (dist < 12f && Random.value < 0.5f) Sfx.At("creak", transform.position, 0.3f);
                }
            }
        }
        // ---------------------------------------------------------------- Hush: a free-roaming stalker
        // He only moves while you are NOT looking at him, and freezes the moment you turn around.
        void TickStalker(float dt)
        {
            float dist = Dist();
            if (P.hidden) { state = "linger"; Animate(0f, dt); return; }
            if (dist < 30f && G.PlayerLooksAt(transform.position))
            {
                state = "frozen";
                if (cue != null) cue.volume = 0.15f;
                Animate(0f, dt);
                return;
            }
            if (cue != null) cue.volume = 0.9f;
            state = "chase";
            target = P.transform.position;
            repath -= dt;
            if (repath <= 0f || path.Count == 0) { repath = 0.5f; SetPath(MX.Tile(target)); }
            float spd = dist > 8f ? 3.6f : 2.6f;
            Move(spd, dt);
            Animate(spd, dt);
            if (dist < 1.0f) Kill("hush", "Hush got you. You looked away.");
        }
        // ---------------------------------------------------------------- security bots: blind, they feel vibrations
        // and call the MXs that belong to the area they guard
        void TickSecBot(float dt)
        {
            if (stun > 0f) { stun -= dt; Animate(0f, dt); return; }
            alarmCd -= dt;
            float dist = Dist();
            bool moving = P.cc.velocity.sqrMagnitude > 0.5f;
            bool feel = false;
            Vector3 src = Vector3.zero;
            if (!P.hidden && moving && !P.sneaking && dist < 6.5f) { feel = true; src = P.transform.position; }
            if (!P.hidden && G.noiseRadius > 0f && dist < G.noiseRadius * 1.3f) { feel = true; src = P.transform.position; }
            var lr = G.LureFor(this);
            if (lr != null && state != "chase") { feel = true; src = lr.pos; }
            if (feel && hasHome && !MX.InRect(home, MX.Tile(src), 2)) feel = false;   // it never leaves its area
            if (feel)
            {
                if (state == "chase") { target = src; lost = 4f; }
                else if (state != "sniff")
                {
                    state = "sniff";
                    sniffT = 1.1f;
                    heardPos = src;
                    Sfx.At("knock", transform.position, 0.8f);
                }
            }
            // the core pulses cyan, and flashes red while it's hunting
            if (coreR != null)
            {
                if (coreIdleM == null)
                {
                    coreIdleM = MX.Mat(new Color(0.25f, 1f, 0.9f), 0.5f, 2.5f);
                    coreOnM = MX.Mat(new Color(1f, 0.15f, 0.1f), 0.5f, 3f);
                    coreOffM = MX.Mat(new Color(0.3f, 0.02f, 0.02f), 0.5f, 3f);
                }
                bool hunting = state == "sniff" || state == "chase";
                bool on = !hunting || Mathf.Repeat(Time.time * 6f, 1f) < 0.5f;
                var coreMat = hunting ? (on ? coreOnM : coreOffM) : coreIdleM;
                if (coreR.sharedMaterial != coreMat) coreR.sharedMaterial = coreMat;
            }
            if (state == "sniff")
            {
                sniffT -= dt;
                Vector3 look = heardPos - transform.position;
                look.y = 0;
                if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), dt * 4f);
                Animate(0f, dt);
                if (sniffT <= 0f)
                {
                    if (alarmCd <= 0f)
                    {
                        alarmCd = 9f;
                        Sfx.At("scream", transform.position, 0.7f);
                        G.Speak("secbot", MXData.Line("secbot", "spot"));
                        G.AlertArea(this, heardPos);
                    }
                    state = "chase";
                    target = heardPos;
                    lost = 4f;
                    repath = 0f;
                }
                return;
            }
            if (state == "chase")
            {
                lost -= dt;
                repath -= dt;
                if (repath <= 0f || path.Count == 0) { repath = 0.5f; SetPath(MX.Tile(target)); }
                if (lost <= 0f || MX.Flat(transform.position, target) < 0.8f) StartSearch();
            }
            else if (state == "linger" || state == "search")
            {
                wait -= dt;
                if (state == "search") transform.Rotate(0, 60f * dt, 0);
                if (wait <= 0f) PickPatrol();
            }
            // security bots never hurt you: they only screech and call the MXs. They stop short of you instead of bumping in.
            float spd = state == "chase" ? (dist < 2.2f ? 0f : 2.4f) : 1.3f;
            Move(spd, dt);
            Animate(spd, dt);
        }

        // Under a catwalk a tall MX would poke through the deck above it: squeeze it just enough to fit under the slab.
        float fitK = 1f, fitT, fitH0; Vector3 fitBase; bool fitInit; Renderer[] fitRs;
        // ---- grounding: an MX whose feet hover (a pose or a model offset) is dropped onto the floor / its podium once, by measuring the posed mesh
        float gT = 1f; Transform gRoot; bool gTried; string gStateSeen = ""; int gRuns;
        void GroundFix()
        {
            if (kind == "sudden" || kind == "pup" && false) return;
            gT -= Time.deltaTime; if (gT > 0f) return; gT = 1.5f;
            string st = sleeping ? "s" : "w";
            if (st == gStateSeen && gRuns >= 2) return;
            if (st != gStateSeen) { gStateSeen = st; gRuns = 0; }
            gRuns++;
            if (!gTried)
            {
                gTried = true;
                var an = GetComponentInChildren<Animator>();
                gRoot = an != null && an.transform != transform ? an.transform : (transform.childCount > 0 ? transform.GetChild(0) : null);
            }
            if (gRoot == null) return;
            float minY = float.MaxValue; var tmp = new Mesh();
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer || r.GetComponent<TextMesh>() != null || r.name == "eye") continue;
                var sk = r as SkinnedMeshRenderer;
                if (sk != null)
                {
                    sk.BakeMesh(tmp); var vs = tmp.vertices; var m = sk.transform.localToWorldMatrix;
                    // BakeMesh output is in the renderer's local space without its scale; apply lossy scale
                    var sc = sk.transform.lossyScale; var rot = sk.transform.rotation; var pos = sk.transform.position;
                    for (int i = 0; i < vs.Length; i++) { float wy = (pos + rot * Vector3.Scale(vs[i], sc)).y; if (wy < minY) minY = wy; }
                }
                else { var bb = r.bounds; if (bb.size.y > 0.05f) minY = Mathf.Min(minY, bb.min.y); }
            }
            Object.Destroy(tmp);
            if (minY == float.MaxValue) return;
            float gap = minY - transform.position.y;
            if (gap > 0.15f && gap < 2.6f) { gRoot.position += Vector3.down * gap; Debug.Log("MXFLOAT " + kind + " dropped " + gap.ToString("0.00")); }
        }

        void LateUpdate()
        {
            var g = Game.I;
            if (g == null || g.level == null || g.level.deck == null) return;
            GroundFix();
            if (!fitInit) { fitInit = true; fitBase = transform.localScale; }
            var t = MX.Tile(transform.position);
            float target = 1f;
            if (g.level.InB(t))
            {
                int di = g.level.deck[t.x, t.y];
                if (di > 0 && di - 1 < g.level.deckH.Count && transform.position.y < g.level.deckH[di - 1] - 1f)
                {
                    fitT -= Time.deltaTime;
                    if (fitT <= 0f || fitH0 <= 0f)
                    {
                        fitT = 0.5f;
                        if (fitRs == null) fitRs = GetComponentsInChildren<Renderer>();
                        float top = float.MinValue;
                        foreach (var r in fitRs) if (r != null && r.enabled && !(r is ParticleSystemRenderer)) top = Mathf.Max(top, r.bounds.max.y);
                        if (top > float.MinValue) fitH0 = Mathf.Max(0.5f, (top - transform.position.y) / Mathf.Max(0.3f, fitK));
                    }
                    float room = g.level.deckH[di - 1] - 0.45f - transform.position.y;
                    if (fitH0 > 0f) target = Mathf.Clamp(room / fitH0, 0.6f, 1f);
                }
            }
            fitK = Mathf.MoveTowards(fitK, target, Time.deltaTime * 0.8f);
            transform.localScale = fitBase * fitK;
        }
    }
}
