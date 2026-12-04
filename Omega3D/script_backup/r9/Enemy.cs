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
        List<Vector2Int> path = new List<Vector2Int>();
        int pi;
        float repath, stuck;
        Vector3 lastPos;
        Transform model, head;
        OmegaRig rig; // the real 3D Omega, if loaded
        float bob;

        // MX Sudden
        public float stare, flee, hop = 2f;
        Vector3 perch;
        List<KeyValuePair<Vector3, Vector3>> perches;

        const int LOS_MASK = ~(1 << 2);
        public AudioSource cue;
        // security bots
        public string areaName = "";
        float sniffT, alarmCd;
        Vector3 heardPos;
        Renderer coreR;
        // asleep in a pod in the MX Center at the start of the night
        public bool sleeping;
        public float wakeT;
        public float grace = 6f;   // no spawn kills: a freshly spawned / woken MX can't catch you for a few seconds

        void Kill(string k, string msg)
        {
            if (grace > 0f) return;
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
            e.target = go.transform.position;
            e.lastPos = go.transform.position;
            e.model = new GameObject("body").transform;
            e.model.SetParent(go.transform, false);
            e.head = MXModel.Build(kind, e.model, kind == "pup" ? 1.1f : 1f, null);
            e.rig = e.model.GetComponentInChildren<OmegaRig>();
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
            src.loop = true;
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 2f;
            src.maxDistance = 26f;
            src.volume = 0.9f;
            src.dopplerLevel = 0f;
            src.mute = Sfx.muted;
            src.time = Random.Range(0f, src.clip.length * 0.9f);
            src.Play();
            e.cue = src;
            return e;
        }

        Game G { get { return Game.I; } }
        Player P { get { return Game.I.player; } }

        public float Dist()
        {
            // standing on a crate or machine doesn't make you safe: MXs reach up and grab you
            float up = Mathf.Clamp(P.transform.position.y - transform.position.y - 0.3f, 0f, 1.4f);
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
            float dist = Dist();
            bool concealed = P.hidden || G.InSteam();
            Vector3 ph = P.HeadPos();
            bool sees = false;
            switch (kind)
            {
                case "omega":
                    sees = !concealed && dist < 13.3f && LOS(ph);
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
                if (!(P.sprinting || dist < 1.9f)) sees = false;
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
                        if (o != null && (o.kind == "pup" || (kind == "allas" && o.kind == "omega")) && o.stun <= 0f) { o.state = "chase"; o.target = target; o.lost = 4f; }
            }
            else if (state == "chase")
            {
                lost -= dt;
                if (lost <= 0f || MX.Flat(transform.position, target) < 0.8f) StartSearch();
            }
            if (state == "chase" && !wasChasing)
            {
                SpeakR(MXData.Line(kind, "spot"));
                Sfx.At("stinger", transform.position, 0.4f);
            }
            talk -= dt;
            if (talk <= 0f)
            {
                talk = Random.Range(9f, 15f);
                if (dist < 15f) SpeakR(MXData.Line(kind, "idle"));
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
            Move(spd, dt);
            Animate(spd, dt);

            // caught
            if (!P.hidden && dist < 1.0f && !(G.officeShut && G.InOffice() && !LOS(P.HeadPos()))) Kill(kind, null);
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
                    s = chasing ? 135f : 70f;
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
                case "teacher": s = chasing ? 135f : 70f; break;
                case "exceller": s = chasing ? 160f : 55f; break;
                case "guard": s = chasing ? 165f : 75f; break;
                case "allas": s = chasing ? 200f : 90f; break;
            }
            return s * k;
        }

        public void StartSearch()
        {
            state = "search";
            wait = Random.Range(1.6f, 3f);
            path.Clear();
        }

        public bool hunter;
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
            path = Pathfinder.Find(MX.Tile(transform.position), goal);
            pi = 0;
        }

        void Move(float spd, float dt)
        {
            if (state == "linger" || state == "search") return;
            Vector3 p = transform.position;
            Vector3 dest;
            if (pi < path.Count) dest = MX.W(path[pi]);
            else if (state == "chase")
            {
                // no path (behind a locked door?): only walk straight at the target when it's right there
                if (MX.Flat(p, target) < 2.5f && LOS(target + Vector3.up) && !Level.I.IsVent(MX.Tile(target))) dest = target;
                else { repath = Mathf.Min(repath, 0.25f); return; }
            }
            else { state = "linger"; wait = Random.Range(1.5f, 4f); return; }
            if (state == "chase" && pi >= path.Count - 1 && Level.I.Walkable(MX.Tile(target))) dest = target;
            Vector3 d = dest - p;
            d.y = 0f;
            float ml = d.magnitude;
            if (ml < 0.25f) { pi++; return; }
            Vector3 step = d / ml * Mathf.Min(spd * dt, ml);
            // never walk into a tile that has just been shut (the office shutter, puzzle doors, chase gates):
            // the path was planned while it was open, so stop and plan again
            var cur = MX.Tile(p);
            var ahead = MX.Tile(p + d / ml * 0.7f);
            if (ahead != cur && Level.I.InB(ahead) && Level.I.dynBlock[ahead.x, ahead.y]) { path.Clear(); pi = 0; repath = 0f; return; }
            transform.position = p + step;
            Quaternion want = Quaternion.LookRotation(d);
            transform.rotation = Quaternion.Slerp(transform.rotation, want, dt * 8f);
            stuck += dt;
            if (stuck > 1.5f)
            {
                if (Vector3.Distance(transform.position, lastPos) < 0.3f) { if (state == "chase") repath = 0f; else PickPatrol(); }
                stuck = 0f;
                lastPos = transform.position;
            }
        }

        float stepT;
        void SpeakR(string line) { if (rig != null) rig.Talk(1.6f); G.Speak(kind, line); }

        void Animate(float spd, float dt)
        {
            if (rig != null)
            {
                // real animations instead of the placeholder bobbing
                if (kind == "aagar") { rig.reaching = state == "chase" && Dist() < 18f; rig.reachTarget = P.HeadPos(); }
                rig.Drive(spd, state, dt);
                if (spd > 0.1f)
                {
                    stepT -= dt * spd;
                    if (stepT <= 0f) { stepT = 1.1f; if (Dist() < 12f) Sfx.At("step", transform.position, 0.6f); }
                }
                return;
            }
            bob += dt * (4f + spd * 2.2f);
            float a = spd > 0.1f ? 1f : 0.2f;
            model.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(bob)) * 0.08f * a, 0);
            model.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(bob) * 4f * a);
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
                    else if (Dist() < 12f) Sfx.At("step", transform.position, kind == "pup" ? 0.3f : 0.6f);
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
            transform.position = perch;
            Face(first.Value);
        }

        void Face(Vector3 wallDir)
        {
            // back against the wall, looking into the room, tilted like it's hanging on
            transform.rotation = Quaternion.LookRotation(-wallDir) * Quaternion.Euler(-35f, 0, 0);
        }

        void TickSudden(float dt)
        {
            if (perches == null) BuildPerches();
            float dist = Vector3.Distance(transform.position, P.HeadPos());
            bool nearHome = MX.InRect(home, MX.Tile(P.transform.position), 4);
            Vector3 to = perch - transform.position;
            float spd = flee > 0f ? 9f : 3.5f;
            if (to.magnitude > 0.01f) transform.position += to.normalized * Mathf.Min(spd * dt, to.magnitude);
            flee = Mathf.Max(0f, flee - dt);
            bool watching = nearHome && !P.hidden && dist < 17.5f && LOS(P.HeadPos());
            bool lit = P.LightsUp(transform.position + Vector3.up * 0.6f, 18f) && LOS(P.HeadPos());
            // eyes widen and redden with the stare
            if (head != null)
            {
                float k = Mathf.Round(stare / 10f) / 10f;
                foreach (Transform c in head)
                    if (c.name == "eye")
                    {
                        c.localScale = Vector3.one * (0.1f + 0.14f * k);
                        c.GetComponent<Renderer>().sharedMaterial = MX.Mat(Color.Lerp(new Color(0.95f, 0.95f, 0.85f), new Color(1f, 0.1f, 0.1f), k), 0.5f, 3f);
                    }
            }
            if (lit && stare > 4f)
            {
                stare = Mathf.Max(0f, stare - 60f);
                flee = 2f;
                Sfx.At("whoosh", transform.position, 1f);
                G.Speak("sudden", MXData.Line("sudden", "flee"));
                var far = perches.FindAll(pp => Vector3.Distance(pp.Key, P.transform.position) > 14f);
                if (far.Count > 0)
                {
                    var pk = far[Random.Range(0, far.Count)];
                    perch = pk.Key;
                    Face(pk.Value);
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
                    perch = best.Key;
                    Face(best.Value);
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
                bool hunting = state == "sniff" || state == "chase";
                bool on = !hunting || Mathf.Repeat(Time.time * 6f, 1f) < 0.5f;
                coreR.sharedMaterial = hunting ? MX.Mat(on ? new Color(1f, 0.15f, 0.1f) : new Color(0.3f, 0.02f, 0.02f), 0.5f, 3f) : MX.Mat(new Color(0.25f, 1f, 0.9f), 0.5f, 2.5f);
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
    }
}
