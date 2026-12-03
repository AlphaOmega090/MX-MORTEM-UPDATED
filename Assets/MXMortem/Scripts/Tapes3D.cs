// MX Mortem - VHS tapes play on real TVs: walk up to a Life Co. AV cart and the tape slides into the VCR and plays
// on the screen (static, the Life Co. card, then the recording line by line with subtitles). No button, no pop-up.
// Also: the Life Co. keycard model.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public partial class Game
    {
        class TapeTV
        {
            public Item it;
            public Transform root, mascot;
            public Renderer screen, tapeIn;
            public TextMesh title, body, osd, who;
            public int tapeId, part, indexInPart, partTotal, totalChars;
            public bool voiced;   // QF4: this tape has a recording in Voice/
            public Material scrM;
            public float glassW, glassH;   // the visible glass, for fitting the caption inside it
            public List<string> lines = new List<string>();
            public string name;
            public float t, lineT;
            public int line = -1;
            public bool playing, done, needCassette;   // needCassette: only plays when you bring its tape and press E
        }
        readonly List<TapeTV> tapeTVs = new List<TapeTV>();
        static Texture2D omegaAtlas;

        void BuildTapeTV(Item it, Vector2Int tile)
        {
            tapeTVs.RemoveAll(x => x.root == null);
            var tv = new TapeTV { it = it };
            var root = new GameObject("TapeTV").transform;
            root.SetParent(chRoot, false);
            root.position = MX.W(tile);
            tv.root = root;
            float k = 1f;
            var pf = Resources.Load<GameObject>("Props/tvcart");
            Transform holder;
            if (pf != null)
            {
                holder = PropFit.Place(pf, root, "tvcart", Quaternion.identity);
                var rs = holder.GetComponentsInChildren<Renderer>();
                if (rs.Length > 0) { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); k = b.size.y / 1.75f; }
            }
            else
            {
                holder = new GameObject("tv").transform; holder.SetParent(root, false);
                MX.Prim(PrimitiveType.Cube, holder, new Vector3(0, 0.6f, 0), new Vector3(0.8f, 1.2f, 0.55f), MX.Mat(new Color(0.25f, 0.25f, 0.28f), 0.4f));
                MX.Prim(PrimitiveType.Cube, holder, new Vector3(0, 1.22f, 0), new Vector3(0.66f, 0.62f, 0.52f), MX.Mat(new Color(0.36f, 0.08f, 0.55f), 0.4f));
            }
            // face the open side of the room
            root.rotation = level.FaceOpen(tile);
            // the glowing screen with the picture and words on it
            var scr = new GameObject("screen").transform;
            scr.SetParent(holder, false);
            scr.localPosition = new Vector3(0, 1.22f * k, -0.352f * k);
            var q = MX.Prim(PrimitiveType.Quad, scr, Vector3.zero, new Vector3(0.5f * k, 0.4f * k, 1f), null);
            // QF6: the glass was SMOOTH 0.9 and emissive - a mirror. The blob in the middle of every
            // VHS screen was the player's flashlight specular reflected off it, which is why lowering the
            // emission never removed it. Matte glass, no specular highlights, no reflection.
            tv.scrM = new Material(MX.Mat(Color.black, 0f, 0f));
            tv.scrM.SetFloat("_Smoothness", 0f); tv.scrM.SetFloat("_Glossiness", 0f);
            tv.scrM.SetFloat("_Metallic", 0f); tv.scrM.SetFloat("_SpecularHighlights", 0f);
            tv.scrM.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            tv.scrM.SetFloat("_EnvironmentReflections", 0f);
            q.GetComponent<Renderer>().sharedMaterial = tv.scrM;
            q.transform.localRotation = Quaternion.identity;
            tv.screen = q.GetComponent<Renderer>();
            tv.glassW = 0.5f * k; tv.glassH = 0.4f * k;
            // SESSION QF5: everything inside the screen keeps 8% of its width as padding. The screen is
            // 0.5k wide (x = +-0.25k), so the text may only occupy |x| <= 0.21k, and it never grows off
            // the glass: the OSD sits in its own strip at the top, the speaker name on the line below it,
            // and the lines under that, three at a time.
            tv.title = MX.Text(scr, new Vector3(0, 0.125f * k, -0.004f), "", new Color(1f, 0.85f, 0.3f), 0.013f * k, 64);
            tv.title.anchor = TextAnchor.UpperCenter; tv.title.alignment = TextAlignment.Center;
            tv.body = MX.Text(scr, new Vector3(0, 0.098f * k, -0.004f), "", Color.white, 0.008f * k, 64);
            tv.body.anchor = TextAnchor.UpperCenter;   // QF4: the captions grow DOWN from under the name
            tv.body.alignment = TextAlignment.Center;
            tv.osd = MX.Text(scr, new Vector3(-0.19f * k, 0.182f * k, -0.004f), "", new Color(0.6f, 1f, 0.6f), 0.0072f * k, 64);
            tv.osd.anchor = TextAnchor.MiddleLeft;
            // QF5: the speaker's name sits on its own line BELOW the OSD, so the two can never overlap
            // (the "PLAY > 00:09" strip used to be drawn through the speaker's name)
            tv.who = MX.Text(scr, new Vector3(-0.19f * k, 0.168f * k, -0.004f), "", Color.white, 0.0075f * k, 64);
            tv.who.anchor = TextAnchor.UpperLeft;
            // a little Omega mascot in the corner of the recording (his happy TV face)
            if (omegaAtlas == null) omegaAtlas = Resources.Load<Texture2D>("Omega/omega_face_atlas");
            if (omegaAtlas != null)
            {
                var mq = MX.Prim(PrimitiveType.Quad, scr, new Vector3(0.17f * k, -0.12f * k, -0.003f), new Vector3(0.13f * k, 0.086f * k, 1f), null);
                var mm = new Material(MX.Mat(Color.black, 0.5f, 1f));
                mm.SetTexture("_BaseMap", omegaAtlas); mm.SetTexture("_EmissionMap", omegaAtlas);
                mm.SetColor("_EmissionColor", Color.white); mm.EnableKeyword("_EMISSION");
                mm.SetTextureScale("_BaseMap", new Vector2(1f / 8f, 1f / 9f)); mm.SetTextureOffset("_BaseMap", new Vector2(0f, 8f / 9f));
                mq.GetComponent<Renderer>().sharedMaterial = mm;
                tv.mascot = mq.transform; mq.SetActive(false);
            }
            // the tape itself, sitting on top of the VCR, waiting
            tv.tapeIn = MX.Prim(PrimitiveType.Cube, holder, new Vector3(-0.05f * k, 0.705f * k, -0.05f * k), new Vector3(0.19f * k, 0.025f * k, 0.105f * k), MX.Mat(new Color(0.06f, 0.06f, 0.07f), 0.6f)).GetComponent<Renderer>();
            MX.Prim(PrimitiveType.Cube, tv.tapeIn.transform, new Vector3(0, 0.6f, 0), new Vector3(0.6f, 0.1f, 0.5f), MX.Mat(new Color(0.95f, 0.92f, 0.85f), 0.3f));
            // text from the story file
            var tp = J.D(MXData.Story["TAPES"]);
            var d = J.L(J.Get(tp, it.id.ToString()));
            tv.name = d.Count > 0 ? J.S(d[0]) : "VHS";
            string text = d.Count > 1 ? J.S(d[1]) : "";
            // QF4: only the first sentence of a paragraph carries "GOODMAN:" in the text, so the speaker is
            // carried forward onto the rest of that paragraph - otherwise the name (and its colour) would
            // vanish for every follow-on line of the conversation.
            string carry = "";
            foreach (var para in text.Split('\n'))
            {
                foreach (var sent0 in SplitSentences(para))
                {
                    string sent = sent0.Trim();
                    if (sent.Length == 0) continue;
                    int cc = sent.IndexOf(':');
                    if (cc > 0 && IsSpeaker(sent.Substring(0, cc)))
                    {
                        carry = sent.Substring(0, cc);
                        tv.lines.Add(sent);
                    }
                    else if (carry != "" && !sent.StartsWith("(") && !sent.StartsWith("\u2014") && !sent.StartsWith("-"))
                        tv.lines.Add(carry + ": " + sent);
                    else
                        tv.lines.Add(sent);
                }
            }
            // QF4: the nine tapes run 1-2 / 3-4 / 5-6 / 7-9, so the counter is per part, not run-wide
            tv.tapeId = it.id;
            tv.part = TapePart(it.id);
            tv.indexInPart = it.id - TapeFirst(tv.part) + 1;
            tv.partTotal = tv.part >= 4 ? 3 : 2;
            for (int i = 0; i < tv.lines.Count; i++) tv.totalChars += tv.lines[i].Length;
            SetScreen(tv, new Color(0.05f, 0.08f, 0.35f), 1.4f);
            tv.osd.text = "STOP";
            foreach (var r in root.GetComponentsInChildren<Collider>()) Destroy(r);
            tapeTVs.Add(tv);
        }

        void PlayTapeAt(TapeTV tv)
        {
            tv.playing = true; tv.t = 0f; tv.line = -1; tv.lineT = 0f;
            tv.it.taken = true; collectedItems.Add(tv.it.key); tapes++;
            carriedTapes.Remove(tv.it.id);
            tv.tapeIn.gameObject.SetActive(true);
            Sfx.At("tape", tv.root.position, 0.9f);
            tv.voiced = MXVoice.TapeHasVoice(tv.tapeId);
            if (tv.voiced) MXVoice.Tape(tv.tapeId, tv.root);   // the recording plays from the VCR itself
            Say("You slide VHS " + tv.tapeId + " into the VCR... (" + tv.indexInPart + "/" + tv.partTotal + ")", 2.5f);
        }

        static List<string> SplitSentences(string s)
        {
            var o = new List<string>(); int st = 0;
            for (int i = 0; i < s.Length; i++)
                if ((s[i] == '.' || s[i] == '!' || s[i] == '?') && (i + 1 == s.Length || s[i + 1] == ' '))
                { o.Add(s.Substring(st, i - st + 1)); st = i + 1; }
            if (st < s.Length) o.Add(s.Substring(st));
            return o;
        }

        static string Wrap(string s, int width)
        {
            var words = s.Split(' '); var sb = new System.Text.StringBuilder(); int col = 0;
            foreach (var w in words)
            {
                if (col > 0 && col + w.Length + 1 > width) { sb.Append('\n'); col = 0; }
                else if (col > 0) { sb.Append(' '); col++; }
                sb.Append(w); col += w.Length;
            }
            return sb.ToString();
        }

        static void SetScreen(TapeTV tv, Color c, float glow)
        {
            tv.scrM.SetColor("_BaseColor", c * 0.3f);
            tv.scrM.SetColor("_EmissionColor", c * glow);
            tv.scrM.EnableKeyword("_EMISSION");
        }

        void TapesTick(float dt)
        {
            foreach (var tv in tapeTVs)
            {
                if (tv.root == null) continue;
                if (!tv.playing && !tv.done && tv.it.taken)
                {   // already watched (checkpoint): show the end screen
                    tv.done = true; tv.tapeIn.gameObject.SetActive(false);
                    SetScreen(tv, new Color(0.05f, 0.08f, 0.35f), 1.4f); tv.title.text = tv.name; tv.body.text = "END OF TAPE"; tv.osd.text = "STOP";
                }
                if (!tv.playing && !tv.done && tv.needCassette)
                {   // a VHS station waiting for its tape
                    float p2 = 1.1f + Mathf.Sin(Time.time * 2f) * 0.3f;
                    SetScreen(tv, new Color(0.05f, 0.08f, 0.35f), p2);
                    tv.title.text = "VHS STATION #" + tv.it.id; tv.body.text = carriedTapes.Contains(tv.it.id) ? "PRESS E TO PLAY" : "NO TAPE";
                    continue;
                }
                if (!tv.playing && !tv.done)
                {
                    Vector3 d = tv.root.position - player.transform.position; d.y = 0;
                    if (d.magnitude < 2.8f && !player.hidden)
                    {
                        // insert the tape and start the recording (it counts as found)
                        tv.playing = true; tv.t = 0f; tv.line = -1; tv.lineT = 0f;
                        tv.it.taken = true; collectedItems.Add(tv.it.key); tapes++;
                        tv.tapeIn.gameObject.SetActive(false);
                        Sfx.At("tape", tv.root.position, 0.9f);
                        tv.voiced = MXVoice.TapeHasVoice(tv.tapeId);
                        if (tv.voiced) MXVoice.Tape(tv.tapeId, tv.root);
                        Say("A tape slides into the VCR... (" + tv.indexInPart + "/" + tv.partTotal + ")", 2.5f);
                    }
                    else
                    {   // idle: a slow blue screen pulse to draw you in
                        float p = 1.1f + Mathf.Sin(Time.time * 2f) * 0.3f;
                        SetScreen(tv, new Color(0.05f, 0.08f, 0.35f), p);
                        tv.title.text = "INSERT TAPE"; tv.body.text = "";
                    }
                    continue;
                }
                if (!tv.playing) continue;
                tv.t += dt;
                float tc = tv.t;
                tv.osd.text = "PLAY >  " + ((int)tc / 60).ToString("00") + ":" + ((int)tc % 60).ToString("00");
                if (tv.t < 1.2f)
                {   // tracking static
                    float n = Random.value;
                    SetScreen(tv, new Color(n, n, n), 1.2f);
                    tv.title.text = ""; tv.body.text = "";
                    continue;
                }
                if (tv.t < 4f)
                {   // the Life Co. title card
                    SetScreen(tv, new Color(0.35f, 0.05f, 0.55f), 1.5f);
                    tv.title.text = "LIFE CO.";
                    tv.body.text = Wrap(tv.name, 26);
                    continue;
                }
                if (tv.mascot != null) { tv.mascot.gameObject.SetActive(true); tv.mascot.localPosition += new Vector3(0, Mathf.Sin(Time.time * 6f) * 0.0004f, 0); }
                tv.lineT -= dt;
                if (tv.lineT <= 0f)
                {
                    tv.line++;
                    if (tv.line >= tv.lines.Count)
                    {
                        tv.playing = false; tv.done = true;
                        if (tv.mascot != null) tv.mascot.gameObject.SetActive(false);
                        SetScreen(tv, new Color(0.05f, 0.08f, 0.35f), 1.4f);
                        tv.title.text = tv.name; tv.body.text = "END OF TAPE"; tv.osd.text = "STOP";
                        continue;
                    }
                    string ln = tv.lines[tv.line];
                    // QF4: a voiced tape's subtitles are spread over the recording in proportion to how many
                    // characters each line has; the silent tapes keep their reading speed.
                    if (tv.voiced && tv.totalChars > 0)
                        tv.lineT = Mathf.Max(0.7f, (MXVoice.TapeLength(tv.tapeId) - 4f) * ln.Length / tv.totalChars);
                    else
                        tv.lineT = 2.2f + ln.Length * 0.05f;
                    ShowTapeLine(tv, ln);
                }
                // a warm, slightly flickering picture with rolling VHS lines
                // QF5: the flicker lives in the BASE colour, not the emission - an emissive picture at
                // this size bloomed into a white blob right across the middle of the screen and hid the words.
                float fl = 0.85f + Mathf.Sin(tv.t * 37f) * 0.04f + (Random.value < 0.03f ? -0.3f : 0f);
                SetScreen(tv, Color.Lerp(new Color(0.42f, 0.18f, 0.62f), new Color(0.55f, 0.3f, 0.75f), Mathf.PingPong(tv.t * 0.3f, 1f)) * fl, 0.05f);
                // stop playing if you walk far away; it picks up where it left off when you come back
                Vector3 dd = tv.root.position - player.transform.position; dd.y = 0;
                if (dd.magnitude > 14f) tv.lineT += dt;
            }
        }

        // ---------------------------------------------------------------- QF4 subtitle styling
        // speaker names keep their colour (OMEGA purple, GOODMAN cold white-blue, HART amber), stage
        // directions are italic grey, and lines that open with a dash are plain white.
        static int TapePart(int id) { return id <= 2 ? 1 : id <= 4 ? 2 : id <= 6 ? 3 : 4; }
        static int TapeFirst(int part) { return part == 1 ? 1 : part == 2 ? 3 : part == 3 ? 5 : 7; }

        static bool IsSpeaker(string s)
        {
            if (s.Length < 2 || s.Length > 22) return false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (char.IsLower(c)) return false;
                if (!char.IsLetterOrDigit(c) && c != ' ' && c != '.' && c != '\'' && c != '-') return false;
            }
            return true;
        }

        static Color SpeakerColor(string who)
        {
            string w = who.Trim().ToUpperInvariant();
            if (w == "OMEGA") return MXData.KindColor("omega");
            if (w == "GOODMAN" || w == "LY" || w == "DR GOODMAN") return new Color(0.78f, 0.9f, 1f);   // cold white-blue
            if (w == "HART") return new Color(1f, 0.72f, 0.28f);                                        // amber
            return Color.white;
        }

        void ShowTapeLine(TapeTV tv, string ln)
        {
            tv.title.text = "";
            tv.who.text = "";
            // QF5: the dead picture was bright enough to bloom over the words. Behind a line of dialogue
            // the glass now sits under the bloom threshold, so the captions stay clean.
            SetScreen(tv, new Color(0.14f, 0.06f, 0.26f), 0.05f);
            tv.body.fontStyle = FontStyle.Normal;
            string who = "", rest = ln;
            int c = ln.IndexOf(':');
            if (c > 0 && IsSpeaker(ln.Substring(0, c)))
            {
                who = ln.Substring(0, c);
                rest = ln.Substring(c + 1).TrimStart();
            }
            Color col = Color.white;
            if (who != "")
            {
                col = SpeakerColor(who);
                tv.who.text = who + ":";
                tv.who.color = col;
                tv.body.color = Color.white;
            }
            else
            {
                string s = ln.TrimStart();
                if (s.StartsWith("(")) { col = new Color(0.62f, 0.62f, 0.66f); tv.body.fontStyle = FontStyle.Italic; }
                tv.body.color = col;
            }
            // QF5: never more than three lines on the glass, and the rest of a long passage pages in
            // time with the recording (about 2.6 s a page) instead of running off the screen.
            // SESSION QF11: 26 characters at this character size measured wider than the 0.5 m glass
            // (the caption ran out past both bezels). 18 keeps every line inside the safe area.
            var bl = Wrap(rest, 18).Split('\n');
            int pages = Mathf.Max(1, (bl.Length + 2) / 3);
            int pg = pages > 1 ? Mathf.FloorToInt(tv.t / 2.6f) % pages : 0;
            string show = "";
            for (int i = pg * 3; i < Mathf.Min(bl.Length, pg * 3 + 3); i++) show += (show.Length > 0 ? "\n" : "") + bl[i];
            tv.body.text = show;
            // a second guard for a line of unusually wide glyphs: squeeze the whole block into the glass
            float nat = 0f;
            foreach (var line in show.Split('\n')) nat = Mathf.Max(nat, line.Length * tv.body.characterSize * tv.body.fontSize * 0.05f);
            float fit = nat > tv.glassW * 0.84f && nat > 0.0001f ? tv.glassW * 0.84f / nat : 1f;
            tv.body.transform.localScale = new Vector3(fit, fit, 1f);
            // the bottom-of-screen subtitle keeps the same colour, so the two read as one voice
            string plain = who != "" ? who + ": " + rest : rest;
            SayC(plain, tv.lineT, col);
        }

        // a Life Co. employee keycard on a lanyard clip
        static void KeycardModel(Transform p, Color c)
        {
            MX.Prim(PrimitiveType.Cube, p, Vector3.zero, new Vector3(0.34f, 0.22f, 0.02f), MX.Mat(c, 0.6f, 0.8f));
            MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.075f, -0.011f), new Vector3(0.34f, 0.07f, 0.004f), MX.Mat(new Color(0.36f, 0.08f, 0.55f), 0.5f));
            MX.Prim(PrimitiveType.Cube, p, new Vector3(-0.1f, -0.03f, -0.011f), new Vector3(0.09f, 0.11f, 0.004f), MX.Mat(new Color(0.95f, 0.92f, 0.85f), 0.4f));
            MX.Prim(PrimitiveType.Cube, p, new Vector3(0.07f, -0.02f, -0.011f), new Vector3(0.06f, 0.045f, 0.004f), MX.Mat(new Color(0.85f, 0.65f, 0.2f), 0.8f, 0f, 1f));
            MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.125f, 0), new Vector3(0.06f, 0.04f, 0.03f), MX.Mat(new Color(0.6f, 0.62f, 0.66f), 0.7f, 0f, 0.9f));
            MX.Text(p, new Vector3(0, 0.075f, -0.015f), "LIFE CO.", new Color(1f, 0.85f, 0.3f), 0.006f, 64);
        }
    }
}
