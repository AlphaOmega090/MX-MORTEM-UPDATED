// MX Mortem - detailed procedural props for Storage and Production.
// Each prop is built from many small primitives so it reads as the real thing up close.
// To use a real 3D model instead, put a prefab at Assets/MXMortem/Resources/Props/<kind> (for example
// Resources/Props/bookshelf.prefab) and the Level uses it in place of these.
using UnityEngine;

namespace MXMortem
{
    public static class PropDetail
    {
        static Material M(float r, float g, float b, float smooth = 0.3f, float emit = 0f, float metal = 0f)
        {
            return MX.Mat(new Color(r, g, b), smooth, emit, metal);
        }

        static GameObject Box(Transform p, float x, float y, float z, float sx, float sy, float sz, Material m)
        {
            return MX.Prim(PrimitiveType.Cube, p, new Vector3(x, y, z), new Vector3(sx, sy, sz), m);
        }

        static GameObject Cyl(Transform p, float x, float y, float z, float d, float h, Material m)
        {
            return MX.Prim(PrimitiveType.Cylinder, p, new Vector3(x, y, z), new Vector3(d, h * 0.5f, d), m);
        }

        // a stable random number per tile, so props don't change between runs
        static float R(Vector2Int t, int salt)
        {
            int h = t.x * 73856093 ^ t.y * 19349663 ^ salt * 83492791;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h & 0x7fffffff) % 10000) / 10000f;
        }

        // ---------------------------------------------------------------- Storage
        public static void Bookshelf(Transform p, Vector2Int t, float s)
        {
            // a tall double-sided wooden bookcase: sides, back, five shelves, rows of books of different sizes
            var wood = M(0.36f, 0.22f, 0.12f, 0.35f);
            var dark = M(0.24f, 0.14f, 0.08f, 0.3f);
            float w = s * 0.96f, h = 2.6f, d = 0.9f;
            Box(p, -w / 2 + 0.04f, h / 2, 0, 0.08f, h, d, wood);
            Box(p, w / 2 - 0.04f, h / 2, 0, 0.08f, h, d, wood);
            Box(p, 0, h - 0.04f, 0, w, 0.08f, d + 0.04f, wood);
            Box(p, 0, h / 2, 0, w - 0.1f, h, 0.04f, dark);
            Color[] spines = {
                new Color(0.55f, 0.12f, 0.12f), new Color(0.12f, 0.25f, 0.5f), new Color(0.15f, 0.4f, 0.2f), new Color(0.65f, 0.55f, 0.28f),
                new Color(0.35f, 0.18f, 0.4f), new Color(0.75f, 0.7f, 0.62f), new Color(0.1f, 0.1f, 0.12f), new Color(0.6f, 0.32f, 0.12f) };
            for (int sh = 0; sh < 5; sh++)
            {
                float y = 0.08f + sh * 0.5f;
                Box(p, 0, y, 0, w - 0.1f, 0.05f, d, wood);
                foreach (float side in new[] { -1f, 1f })
                {
                    float x = -w / 2 + 0.12f;
                    int n = 0;
                    while (x < w / 2 - 0.15f && n < 30)
                    {
                        float bw = 0.05f + R(t, sh * 97 + n * 7 + (side > 0 ? 3 : 0)) * 0.06f;
                        float bh = 0.28f + R(t, sh * 31 + n * 13) * 0.14f;
                        float gap = R(t, sh * 11 + n * 5 + 1);
                        if (gap > 0.93f) { x += 0.15f; n++; continue; }   // a missing book
                        var col = spines[(int)(R(t, sh * 17 + n * 3 + (side > 0 ? 9 : 0)) * spines.Length) % spines.Length];
                        var bk = Box(p, x + bw / 2, y + 0.03f + bh / 2, side * 0.22f, bw, bh, 0.36f, MX.Mat(col, 0.25f));
                        if (gap > 0.86f) bk.transform.localRotation = Quaternion.Euler(0, 0, side * 12f);   // leaning
                        x += bw + 0.008f;
                        n++;
                    }
                }
            }
        }

        public static void FilingCabinet(Transform p, Vector2Int t)
        {
            // four-drawer steel filing cabinet with handles and paper labels; one drawer left open
            var steel = M(0.48f, 0.5f, 0.53f, 0.55f, 0f, 0.7f);
            var trim = M(0.3f, 0.31f, 0.33f, 0.5f, 0f, 0.8f);
            var handle = M(0.75f, 0.76f, 0.78f, 0.9f, 0f, 1f);
            var label = M(0.93f, 0.9f, 0.8f, 0.1f);
            Box(p, 0, 0.75f, 0, 1.1f, 1.5f, 0.85f, steel);
            Box(p, 0, 1.51f, 0, 1.12f, 0.03f, 0.87f, trim);
            int open = (int)(R(t, 5) * 6f);
            for (int i = 0; i < 4; i++)
            {
                float y = 0.2f + i * 0.355f;
                float out_ = i == open ? 0.35f : 0f;
                var dr = new GameObject("drawer").transform;
                dr.SetParent(p, false);
                dr.localPosition = new Vector3(0, y, -0.43f - out_);
                Box(dr, 0, 0.0f, 0, 1.0f, 0.32f, 0.03f, steel);
                Box(dr, 0, 0.08f, -0.03f, 0.3f, 0.05f, 0.05f, handle);
                Box(dr, 0, -0.06f, -0.017f, 0.22f, 0.08f, 0.005f, label);
                if (out_ > 0f)
                {
                    Box(dr, 0, -0.02f, 0.3f, 0.96f, 0.26f, 0.6f, trim);
                    for (int f = 0; f < 6; f++)
                        Box(dr, -0.35f + f * 0.14f, 0.05f, 0.3f, 0.02f, 0.3f, 0.55f, MX.Mat(new Color(0.85f, 0.78f, 0.55f), 0.1f));
                }
            }
            // a few loose papers on top
            Box(p, 0.15f, 1.53f, 0.05f, 0.3f, 0.01f, 0.4f, label).transform.localRotation = Quaternion.Euler(0, 20f * R(t, 9), 0);
        }

        public static void MetalShelving(Transform p, Vector2Int t, float s)
        {
            // industrial steel shelving with cardboard boxes, paint cans and bins
            var post = M(0.25f, 0.4f, 0.6f, 0.4f, 0f, 0.7f);
            var plank = M(0.6f, 0.45f, 0.25f, 0.2f);
            float w = s * 0.96f, d = 0.9f;
            foreach (float x in new[] { -w / 2 + 0.05f, w / 2 - 0.05f })
                foreach (float z in new[] { -d / 2 + 0.05f, d / 2 - 0.05f })
                    Box(p, x, 1.2f, z, 0.07f, 2.4f, 0.07f, post);
            for (int sh = 0; sh < 4; sh++)
            {
                float y = 0.15f + sh * 0.7f;
                Box(p, 0, y, 0, w, 0.05f, d, plank);
                Box(p, 0, y + 0.03f, -d / 2, w, 0.08f, 0.04f, M(0.95f, 0.55f, 0.1f, 0.4f));
                int n = 2 + (int)(R(t, sh) * 3f);
                for (int i = 0; i < n; i++)
                {
                    float r = R(t, sh * 10 + i);
                    float bx = -w / 2 + 0.3f + i * (w - 0.5f) / n;
                    if (r < 0.6f)
                    {
                        float bs = 0.3f + r * 0.3f;
                        Box(p, bx, y + 0.03f + bs / 2, 0, bs * 1.2f, bs, 0.6f, M(0.62f, 0.48f, 0.3f, 0.15f));
                        Box(p, bx, y + 0.03f + bs * 0.75f, -0.301f, bs * 0.5f, bs * 0.15f, 0.005f, M(0.95f, 0.95f, 0.9f));
                    }
                    else if (r < 0.8f)
                    {
                        for (int c = 0; c < 3; c++) Cyl(p, bx - 0.15f + c * 0.15f, y + 0.15f, 0, 0.13f, 0.22f, M(0.7f, 0.15f + c * 0.2f, 0.15f, 0.5f, 0f, 0.6f));
                    }
                    else Box(p, bx, y + 0.2f, 0, 0.45f, 0.35f, 0.55f, M(0.15f, 0.35f, 0.75f, 0.4f));
                }
            }
        }

        public static void Cubby(Transform p, Vector2Int t, float s)
        {
            var wood = M(0.7f, 0.5f, 0.3f, 0.3f);
            Box(p, 0, 0.9f, 0, s * 0.9f, 1.8f, 0.6f, wood);
            Color[] c = { new Color(0.9f, 0.3f, 0.3f), new Color(0.3f, 0.6f, 0.95f), new Color(1f, 0.8f, 0.2f), new Color(0.4f, 0.85f, 0.45f) };
            for (int r = 0; r < 3; r++)
                for (int i = 0; i < 3; i++)
                    Box(p, -0.55f + i * 0.55f, 0.35f + r * 0.55f, -0.29f, 0.45f, 0.45f, 0.04f, MX.Mat(c[(i + r + t.x) % 4], 0.3f));
        }

        public static void Crate(Transform p, Vector2Int t)
        {
            // a slatted wooden crate, sometimes with a smaller one stacked on top
            var wood = M(0.55f, 0.4f, 0.22f, 0.2f);
            var slat = M(0.42f, 0.3f, 0.16f, 0.2f);
            float sz = 1.4f;
            Box(p, 0, sz / 2, 0, sz, sz, sz, wood);
            foreach (float a in new[] { -1f, 1f })
            {
                Box(p, a * (sz / 2 + 0.01f), sz / 2, 0, 0.04f, sz * 0.15f, sz, slat);
                Box(p, 0, sz / 2, a * (sz / 2 + 0.01f), sz, sz * 0.15f, 0.04f, slat);
                Box(p, 0, sz / 2, a * (sz / 2 + 0.01f), 0.12f, sz, 0.04f, slat).transform.localRotation = Quaternion.Euler(0, 0, 45);
            }
            MX.Text(p, new Vector3(0, sz * 0.75f, -sz / 2 - 0.03f), "LIFE CO.", new Color(0.2f, 0.12f, 0.05f), 0.03f);
            if (R(t, 2) > 0.5f)
            {
                var top = Box(p, 0.1f, sz + 0.4f, 0.05f, 0.8f, 0.8f, 0.8f, wood);
                top.transform.localRotation = Quaternion.Euler(0, 15f + R(t, 3) * 30f, 0);
            }
        }

        public static void Barrel(Transform p, Vector2Int t)
        {
            bool mxm = R(t, 4) > 0.5f;
            var body = mxm ? M(0.75f, 0.6f, 0.1f, 0.4f, 0f, 0.5f) : M(0.2f, 0.3f, 0.5f, 0.4f, 0f, 0.5f);
            var ring = M(0.2f, 0.2f, 0.22f, 0.5f, 0f, 0.8f);
            Cyl(p, 0, 0.65f, 0, 1f, 1.3f, body);
            foreach (float y in new[] { 0.25f, 0.65f, 1.05f }) Cyl(p, 0, y, 0, 1.03f, 0.05f, ring);
            if (mxm) MX.Text(p, new Vector3(0, 0.75f, -0.52f), "mxm\n! TOXIC !", Color.black, 0.025f);
        }

        // ---------------------------------------------------------------- Production
        public static void Press(Transform p)
        {
            // a hydraulic press: base plate, four columns, top block, piston and a half-stamped MX face plate
            var steel = M(0.35f, 0.37f, 0.4f, 0.45f, 0f, 0.8f);
            var yellow = M(0.95f, 0.72f, 0.08f, 0.45f);
            var chrome = M(0.8f, 0.82f, 0.85f, 0.95f, 0f, 1f);
            Box(p, 0, 0.3f, 0, 1.7f, 0.6f, 1.5f, steel);
            foreach (float x in new[] { -0.7f, 0.7f })
                foreach (float z in new[] { -0.55f, 0.55f })
                    Cyl(p, x, 1.6f, z, 0.16f, 2.2f, chrome);
            Box(p, 0, 2.9f, 0, 1.8f, 0.5f, 1.6f, yellow);
            Cyl(p, 0, 2.3f, 0, 0.45f, 0.8f, chrome);
            Box(p, 0, 1.85f, 0, 1.0f, 0.15f, 0.9f, steel);
            Cyl(p, 0, 0.65f, 0, 0.7f, 0.08f, M(0.6f, 0.62f, 0.66f, 0.8f, 0f, 1f));
            Box(p, 0.85f, 1.0f, -0.76f, 0.3f, 0.5f, 0.05f, M(0.15f, 0.15f, 0.17f));
            MX.Prim(PrimitiveType.Sphere, p, new Vector3(0.85f, 1.1f, -0.8f), Vector3.one * 0.12f, MX.Mat(new Color(1f, 0.1f, 0.1f), 0.5f, 2f));
            // black and yellow hazard stripes on the floor
            for (int i = 0; i < 6; i++)
                Box(p, -0.8f + i * 0.32f, 0.01f, -0.95f, 0.16f, 0.02f, 0.25f, i % 2 == 0 ? yellow : M(0.05f, 0.05f, 0.05f));
        }

        public static void RobotArm(Transform p, Vector2Int t)
        {
            // an orange industrial robot arm: base, turret, upper and lower arm, wrist and a claw
            var orange = M(0.95f, 0.45f, 0.08f, 0.5f);
            var grey = M(0.25f, 0.26f, 0.28f, 0.5f, 0f, 0.7f);
            Cyl(p, 0, 0.15f, 0, 1.3f, 0.3f, grey);
            var turret = new GameObject("turret").transform;
            turret.SetParent(p, false);
            turret.localPosition = new Vector3(0, 0.3f, 0);
            turret.localRotation = Quaternion.Euler(0, R(t, 1) * 360f, 0);
            Cyl(turret, 0, 0.35f, 0, 0.9f, 0.7f, orange);
            var shoulder = new GameObject("shoulder").transform;
            shoulder.SetParent(turret, false);
            shoulder.localPosition = new Vector3(0, 0.8f, 0);
            shoulder.localRotation = Quaternion.Euler(-35f, 0, 0);
            MX.Prim(PrimitiveType.Sphere, shoulder, Vector3.zero, Vector3.one * 0.55f, grey);
            Box(shoulder, 0, 0.75f, 0, 0.38f, 1.5f, 0.38f, orange);
            var elbow = new GameObject("elbow").transform;
            elbow.SetParent(shoulder, false);
            elbow.localPosition = new Vector3(0, 1.5f, 0);
            elbow.localRotation = Quaternion.Euler(95f, 0, 0);
            MX.Prim(PrimitiveType.Sphere, elbow, Vector3.zero, Vector3.one * 0.45f, grey);
            Box(elbow, 0, 0.6f, 0, 0.3f, 1.2f, 0.3f, orange);
            var wrist = new GameObject("wrist").transform;
            wrist.SetParent(elbow, false);
            wrist.localPosition = new Vector3(0, 1.25f, 0);
            Cyl(wrist, 0, 0, 0, 0.3f, 0.2f, grey);
            Box(wrist, -0.12f, 0.2f, 0, 0.06f, 0.3f, 0.12f, grey);
            Box(wrist, 0.12f, 0.2f, 0, 0.06f, 0.3f, 0.12f, grey);
            // cable from the base
            Cyl(p, 0.5f, 0.05f, 0.3f, 0.1f, 0.1f, M(0.05f, 0.05f, 0.05f)).transform.localRotation = Quaternion.Euler(0, 0, 90);
        }

        public static void Generator(Transform p)
        {
            var green = M(0.18f, 0.32f, 0.22f, 0.4f, 0f, 0.5f);
            var steel = M(0.4f, 0.42f, 0.45f, 0.6f, 0f, 0.8f);
            Box(p, 0, 0.9f, 0, 1.8f, 1.6f, 1.4f, green);
            for (int i = 0; i < 8; i++) Box(p, -0.7f + i * 0.2f, 1.2f, -0.71f, 0.08f, 0.6f, 0.02f, steel);   // cooling fins
            foreach (float x in new[] { -0.45f, 0.45f })
            {
                Cyl(p, x, 0.5f, -0.72f, 0.3f, 0.02f, M(0.95f, 0.95f, 0.9f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
                Box(p, x + 0.05f, 0.52f, -0.74f, 0.12f, 0.02f, 0.01f, M(0.8f, 0.1f, 0.1f));
            }
            Cyl(p, 0.6f, 2.1f, 0.3f, 0.25f, 1.0f, steel);
            MX.Prim(PrimitiveType.Sphere, p, new Vector3(-0.7f, 1.8f, -0.72f), Vector3.one * 0.12f, MX.Mat(new Color(0.2f, 1f, 0.3f), 0.5f, 2f));
        }

        public static void Boiler(Transform p)
        {
            var copper = M(0.6f, 0.35f, 0.2f, 0.6f, 0f, 0.9f);
            var iron = M(0.18f, 0.18f, 0.2f, 0.4f, 0f, 0.8f);
            Cyl(p, 0, 1.3f, 0, 1.6f, 2.6f, copper);
            foreach (float y in new[] { 0.4f, 1.3f, 2.2f }) Cyl(p, 0, y, 0, 1.65f, 0.08f, iron);
            Cyl(p, 0, 2.9f, 0, 0.35f, 1.0f, iron);
            Cyl(p, 0, 1.4f, -0.8f, 0.35f, 0.04f, M(0.95f, 0.95f, 0.9f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
            Cyl(p, 0.75f, 0.9f, 0, 0.2f, 1.2f, iron).transform.localRotation = Quaternion.Euler(0, 0, 90);
            MX.Prim(PrimitiveType.Sphere, p, new Vector3(0, 0.5f, -0.78f), new Vector3(0.5f, 0.3f, 0.1f), MX.Mat(new Color(1f, 0.4f, 0.1f), 0.5f, 2.5f));
        }

        public static void Vat(Transform p)
        {
            // a tall mxm tank: steel ring frame, a glass window showing the silver serum, pipes and a warning sign
            var steel = M(0.4f, 0.42f, 0.46f, 0.6f, 0f, 0.9f);
            var serum = MX.Mat(new Color(0.75f, 0.77f, 0.82f), 0.95f, 0.35f, 1f);
            Cyl(p, 0, 0.2f, 0, 1.8f, 0.4f, steel);
            Cyl(p, 0, 1.6f, 0, 1.55f, 2.4f, MX.Glass(new Color(0.6f, 0.9f, 1f), 0.25f));
            Cyl(p, 0, 1.25f, 0, 1.45f, 1.7f, serum);
            Cyl(p, 0, 2.9f, 0, 1.8f, 0.3f, steel);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                Cyl(p, Mathf.Cos(a) * 0.82f, 1.6f, Mathf.Sin(a) * 0.82f, 0.1f, 2.6f, steel);
            }
            Cyl(p, 0, 3.4f, 0, 0.3f, 0.8f, steel);
            Box(p, 0, 2.3f, -0.92f, 0.6f, 0.4f, 0.02f, M(0.95f, 0.8f, 0.1f));
            MX.Text(p, new Vector3(0, 2.3f, -0.94f), "mxm", Color.black, 0.04f);
        }

        public static void Console(Transform p)
        {
            // a control desk: angled panel with buttons, sliders and two glowing screens
            var body = M(0.22f, 0.24f, 0.27f, 0.45f, 0f, 0.6f);
            Box(p, 0, 0.5f, 0, 1.8f, 1.0f, 0.9f, body);
            var panel = Box(p, 0, 1.1f, -0.15f, 1.8f, 0.08f, 0.7f, M(0.15f, 0.16f, 0.18f));
            panel.transform.localRotation = Quaternion.Euler(-25f, 0, 0);
            Color[] bc = { Color.red, Color.yellow, Color.green, new Color(0.2f, 0.6f, 1f) };
            for (int i = 0; i < 12; i++)
                MX.Prim(PrimitiveType.Cylinder, p, new Vector3(-0.75f + (i % 6) * 0.3f, 1.15f + (i / 6) * 0.1f, -0.3f + (i / 6) * 0.2f), new Vector3(0.08f, 0.02f, 0.08f), MX.Mat(bc[i % 4], 0.5f, 1.5f));
            foreach (float x in new[] { -0.45f, 0.45f })
            {
                Box(p, x, 1.65f, 0.25f, 0.75f, 0.5f, 0.06f, M(0.1f, 0.1f, 0.12f));
                Box(p, x, 1.65f, 0.21f, 0.65f, 0.4f, 0.01f, MX.Mat(new Color(0.15f, 0.75f, 0.6f), 0.9f, 1.2f));
            }
        }
    }
}
