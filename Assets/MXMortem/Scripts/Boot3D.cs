// MX Mortem - SESSION QF8: the boot sequence. The game opens on a short 3D shot of a VHS cassette
// sliding into a VCR under a CRT in a dark room. The tape clunks home, the camera pushes into the
// screen until the glass fills the frame, and the full-screen tape picture (GameUI's intro) takes over.
using UnityEngine;

namespace MXMortem
{
public class Boot3D : MonoBehaviour
{
    public static Boot3D I;
    public Camera cam;
    public float t;
    public bool done;
    public bool hold;      // the tour freezes the shot on a chosen moment to photograph it

    bool playedIn, playedClunk, logged;
    Transform tape, screen;
    Light lamp;
    readonly Vector3 tapeFrom = new Vector3(-0.42f, 1.0f, 0.0f);
    readonly Vector3 tapeTo = new Vector3(0f, 0.858f, 0.50f);

    void Awake()
    {
        I = this;
        BuildRig();          // built here, not in Start: the tour can ask for the shot on its first frame
    }

    public static void Build(Transform parent)
    {
        if (I != null) return;
        var go = new GameObject("Boot3D");
        go.transform.SetParent(parent, false);
        go.AddComponent<Boot3D>();
    }

    static Material Mat(Color c, float smooth, Color? emis = null)
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        var m = new Material(sh);
        m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        if (emis.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emis.Value);
        }
        return m;
    }

    static Transform Box(Transform parent, string n, Vector3 pos, Vector3 size, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = n;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        var col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go.transform;
    }

    static Transform Plane(Transform parent, string n, Vector3 pos, Vector3 euler, float scale, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
        go.name = n;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = Vector3.one * scale;
        var col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go.transform;
    }

    void BuildRig()
    {
        // the room sits far below the factory, in five inward-facing planes, so nothing of the level
        // shows through behind the TV
        var root = new GameObject("boot_rig").transform;
        root.SetParent(transform, false);
        root.position = new Vector3(0f, -400f, 0f);

        var wall = Mat(new Color(0.1f, 0.09f, 0.12f), 0.05f);
        var desk = Mat(new Color(0.2f, 0.16f, 0.13f), 0.25f);
        var shell = Mat(new Color(0.13f, 0.13f, 0.15f), 0.3f);
        var dark = Mat(new Color(0.02f, 0.02f, 0.025f), 0.1f);

        Plane(root, "floor", new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), 1.2f, wall);
        Plane(root, "back", new Vector3(0f, 2.2f, 2.2f), new Vector3(-90f, 0f, 0f), 1.2f, wall);
        Plane(root, "left", new Vector3(-2.2f, 2.2f, 0f), new Vector3(0f, 0f, -90f), 1.2f, wall);
        Plane(root, "right", new Vector3(2.2f, 2.2f, 0f), new Vector3(0f, 0f, 90f), 1.2f, wall);
        Plane(root, "ceiling", new Vector3(0f, 4f, 0f), new Vector3(180f, 0f, 0f), 1.2f, wall);

        // the desk, the VCR and the CRT
        Box(root, "desk_top", new Vector3(0f, 0.72f, 0.6f), new Vector3(1.5f, 0.06f, 0.95f), desk);
        Box(root, "desk_leg0", new Vector3(-0.68f, 0.36f, 0.2f), new Vector3(0.06f, 0.72f, 0.06f), desk);
        Box(root, "desk_leg1", new Vector3(0.68f, 0.36f, 0.2f), new Vector3(0.06f, 0.72f, 0.06f), desk);
        Box(root, "desk_leg2", new Vector3(-0.68f, 0.36f, 1.0f), new Vector3(0.06f, 0.72f, 0.06f), desk);
        Box(root, "desk_leg3", new Vector3(0.68f, 0.36f, 1.0f), new Vector3(0.06f, 0.72f, 0.06f), desk);

        Box(root, "vcr_body", new Vector3(0f, 0.815f, 0.62f), new Vector3(0.54f, 0.1f, 0.34f), shell);
        Box(root, "vcr_slot", new Vector3(0f, 0.845f, 0.452f), new Vector3(0.34f, 0.028f, 0.02f), dark);
        Box(root, "vcr_led", new Vector3(0.2f, 0.83f, 0.452f), new Vector3(0.02f, 0.012f, 0.01f), Mat(Color.black, 0.1f, new Color(0.2f, 1f, 0.35f) * 2.5f));

        Box(root, "crt_body", new Vector3(0f, 1.06f, 1.02f), new Vector3(0.78f, 0.6f, 0.5f), shell);
        Box(root, "crt_bez", new Vector3(0f, 1.06f, 0.775f), new Vector3(0.7f, 0.52f, 0.04f), dark);
        screen = Plane(root, "crt_glass", new Vector3(0f, 1.07f, 0.76f), new Vector3(-90f, 0f, 0f), 1f,
                       Mat(new Color(0.03f, 0.05f, 0.045f), 0.55f, new Color(0.32f, 0.85f, 0.45f) * 0.5f));
        screen.localScale = new Vector3(0.06f, 1f, 0.042f);

        // the cassette, straight from the collectable model the game already ships
        var vhs = Resources.Load<GameObject>("Collectables/SF_vhs");
        if (vhs != null)
        {
            // QF10: size and centre the cassette from ALL its renderers with the rotation reset, and hang it
            // under a holder at the centre, so the mesh pivot (off to one side) can't pull it out of frame.
            var holder = new GameObject("boot_tape");
            holder.transform.SetParent(root, false);
            var g = Instantiate(vhs, holder.transform);
            g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; g.transform.localScale = Vector3.one;
            foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c);
            var rs = g.GetComponentsInChildren<Renderer>();
            Bounds Bnd() { bool any = false; var bb = new Bounds(holder.transform.position, Vector3.zero); foreach (var r in rs) { if (!any) { bb = r.bounds; any = true; } else bb.Encapsulate(r.bounds); } return bb; }
            var b = Bnd();
            float s = Mathf.Max(0.0001f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
            float k = 0.2f / s;                                   // longest edge = 20 cm, a real cassette
            g.transform.localScale = Vector3.one * k;
            var b2 = Bnd();
            g.transform.position += holder.transform.position - b2.center;   // mesh centre on the holder
            holder.transform.localPosition = tapeFrom;
            holder.transform.rotation = Quaternion.Euler(-18f, -26f, 0f);
            Debug.Log("QF10 boot tape bounds=" + b.size.ToString("0.000") + " scale=" + k.ToString("0.0000"));
            tape = holder.transform;
        }
        else
        {
            // fallback: a plain black slab the size of a cassette, so the shot still reads
            tape = Box(root, "boot_tape", tapeFrom, new Vector3(0.19f, 0.025f, 0.11f), dark);
            Debug.Log("QF8 boot tape model missing, using a slab");
        }

        var lgo = new GameObject("boot_lamp");
        lgo.transform.SetParent(root, false);
        lamp = lgo.AddComponent<Light>();
        lamp.type = LightType.Point;
        lamp.range = 8f;
        lamp.intensity = 17f;
        lamp.color = new Color(1f, 0.86f, 0.68f);
        lamp.transform.localPosition = new Vector3(0.5f, 2.1f, 0.4f);

        var fill = new GameObject("boot_fill").AddComponent<Light>();
        fill.transform.SetParent(root, false);
        fill.type = LightType.Point;
        fill.range = 7f;
        fill.intensity = 5.5f;
        fill.color = new Color(0.55f, 0.65f, 1f);
        fill.transform.localPosition = new Vector3(-0.9f, 1.3f, -0.5f);

        var cgo = new GameObject("boot_cam");
        cgo.transform.SetParent(root, false);
        cam = cgo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = 0.02f;
        cam.farClipPlane = 40f;
        cam.depth = 30f;
        cam.fieldOfView = 42f;
        cam.transform.localPosition = new Vector3(0f, 1.13f, -0.95f);
        cam.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, 1.02f, 0.9f) - cam.transform.localPosition);
    }

    // called once per frame by Game while state == "boot"
    public void Tick(float dt)
    {
        if (!hold) t += dt;
        float k = Mathf.Clamp01(t / 3.2f);
        float e = k * k * (3f - 2f * k);
        if (cam != null)
        {
            cam.transform.localPosition = Vector3.Lerp(new Vector3(0f, 1.13f, -0.95f), new Vector3(0f, 1.082f, 0.3f), e);
            Vector3 lk = Vector3.Lerp(new Vector3(0f, 1.02f, 0.95f), new Vector3(0f, 1.07f, 0.76f), e);
            cam.transform.localRotation = Quaternion.LookRotation(lk - cam.transform.localPosition);
            cam.fieldOfView = Mathf.Lerp(42f, 17f, e);
        }
        if (tape != null && tape.gameObject.activeSelf)
        {
            float ti = Mathf.Clamp01((t - 0.25f) / 1.15f);
            float te = ti * ti * (3f - 2f * ti);   // QF10: smoothstep - the old ti*ti left it far to the left until the last moment
            tape.localPosition = Vector3.Lerp(tapeFrom, tapeTo, te);
            tape.rotation = Quaternion.Euler(Mathf.Lerp(-18f, 0f, ti), Mathf.Lerp(-26f, 0f, ti), 0f);
            if (ti >= 1f) tape.gameObject.SetActive(false);
        }
        if (screen != null && lamp != null)
        {
            // the tube warms up: the glass brightens over the first second, then the scan settles
            float warm = Mathf.Clamp01(t / 0.9f);
            var mr = screen.GetComponent<MeshRenderer>();
            if (mr != null && mr.material != null)
                mr.material.SetColor("_EmissionColor", new Color(0.32f, 0.85f, 0.45f) * (0.45f + 0.75f * warm));
            lamp.intensity = 17f + 1.5f * Mathf.PerlinNoise(t * 6f, 0.3f);
        }
        if (!playedIn && t > 0.3f) { playedIn = true; Sfx.Play("tape", 0.9f, 1.1f); }
        if (!playedClunk && t > 1.4f)
        {
            playedClunk = true;
            Sfx.Play("slam", 0.7f, 1.3f);          // the VCR swallowing the tape
            Sfx.Play("tape", 0.8f, 0.9f);
        }
        if (!logged && t > 0.4f)
        {
            logged = true;
            int n = 0; foreach (var r in GetComponentsInChildren<Renderer>()) if (r != null) n++;
            var rigc = transform.Find("boot_rig");
            Debug.Log("QF8 boot cam=" + (cam != null ? cam.transform.position.ToString("0.00") + " enabled=" + cam.enabled : "null") +
                      " rig=" + (rigc != null ? rigc.position.ToString("0.00") : "none") + " renderers=" + n +
                      " lights=" + FindObjectsByType<Light>(FindObjectsSortMode.None).Length);
        }
        if (t >= 3.35f) done = true;
    }

    public void Stop()
    {
        if (cam != null) cam.enabled = false;
    }

    // QF8: run the shot again from the top (the tour uses this, and so would a "watch the intro" option)
    public void Restart()
    {
        t = 0f; done = false; playedIn = false; playedClunk = false;
        if (cam != null) { cam.enabled = true; cam.fieldOfView = 42f; }
        if (tape != null)
        {
            tape.gameObject.SetActive(true);
            tape.localPosition = tapeFrom;
            tape.rotation = Quaternion.Euler(-18f, -26f, 0f);
        }
    }
}
}
