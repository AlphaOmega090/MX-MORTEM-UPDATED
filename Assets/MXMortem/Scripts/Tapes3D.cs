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
            public TextMesh title, body, osd;
            public Material scrM;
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
            tv.scrM = new Material(MX.Mat(Color.black, 0.9f, 1f));
            q.GetComponent<Renderer>().sharedMaterial = tv.scrM;
            q.transform.localRotation = Quaternion.identity;
            tv.screen = q.GetComponent<Renderer>();
            tv.title = MX.Text(scr, new Vector3(0, 0.11f * k, -0.004f), "", new Color(1f, 0.85f, 0.3f), 0.0075f * k, 64);
            tv.body = MX.Text(scr, new Vector3(0, -0.04f * k, -0.004f), "", Color.white, 0.0052f * k, 64);
            tv.osd = MX.Text(scr, new Vector3(-0.15f * k, 0.165f * k, -0.004f), "", new Color(0.6f, 1f, 0.6f), 0.0042f * k, 64);
            tv.osd.anchor = TextAnchor.MiddleLeft;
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
            foreach (var para in text.Split('\n'))
                foreach (var sent in SplitSentences(para))
                    if (sent.Trim().Length > 0) tv.lines.Add(sent.Trim());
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
            Say("You slide tape #" + tv.it.id + " into the VCR... (" + tapes + "/" + J.L(J.Get(ch, "tapes")).Count + ")", 2.5f);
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
                        Say("A tape slides into the VCR... (" + tapes + "/" + J.L(J.Get(ch, "tapes")).Count + ")", 2.5f);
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
                    tv.lineT = 2.2f + ln.Length * 0.05f;
                    tv.title.text = "";
                    tv.body.text = Wrap(ln, 30);
                    Say(ln, tv.lineT);   // subtitles at the bottom of your screen too
                }
                // a warm, slightly flickering picture with rolling VHS lines
                float fl = 1.25f + Mathf.Sin(tv.t * 37f) * 0.05f + (Random.value < 0.03f ? -0.4f : 0f);
                SetScreen(tv, Color.Lerp(new Color(0.12f, 0.05f, 0.22f), new Color(0.2f, 0.1f, 0.3f), Mathf.PingPong(tv.t * 0.3f, 1f)), fl);
                // stop playing if you walk far away; it picks up where it left off when you come back
                Vector3 dd = tv.root.position - player.transform.position; dd.y = 0;
                if (dd.magnitude > 14f) tv.lineT += dt;
            }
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
