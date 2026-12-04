using UnityEngine;
namespace MXMortem
{
    // Hand-built pickup models for items that have no downloaded asset (mask, bone, MX head / body parts).
    public static class CollectModels
    {
        static Material M(Color c, float a = 0.4f, float e = 0f, float m = 0f) { return MX.Mat(c, a, e, m); }
        static GameObject P(PrimitiveType t, Transform p, Vector3 pos, Vector3 sc, Material mat) { var g = MX.Prim(t, p, pos, sc, mat); return g; }

        // Omega 030 mask: white face plate, round dark goggles with cyan ^ ^ eyes, red cheeks, smile, strap
        public static void Mask(Transform t)
        {
            var white = M(new Color(0.93f, 0.92f, 0.95f), 0.5f);
            var dark = M(new Color(0.03f, 0.04f, 0.06f), 0.9f);
            var cyan = M(new Color(0.2f, 0.95f, 1f), 0.3f, 3f);
            var red = M(new Color(0.9f, 0.1f, 0.12f), 0.4f, 0.4f);
            P(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(0.36f, 0.44f, 0.12f), white);
            foreach (float x in new[] { -0.085f, 0.085f })
            {
                P(PrimitiveType.Cylinder, t, new Vector3(x, 0.05f, -0.045f), new Vector3(0.12f, 0.012f, 0.12f), dark).transform.localRotation = Quaternion.Euler(90, 0, 0);
                foreach (float s in new[] { -35f, 35f })
                {
                    var c = P(PrimitiveType.Cube, t, new Vector3(x + Mathf.Sign(s) * -0.012f, 0.055f, -0.06f), new Vector3(0.012f, 0.05f, 0.006f), cyan);
                    c.transform.localRotation = Quaternion.Euler(0, 0, s);
                }
                P(PrimitiveType.Cylinder, t, new Vector3(x * 1.35f, -0.04f, -0.045f), new Vector3(0.05f, 0.006f, 0.05f), red).transform.localRotation = Quaternion.Euler(90, 0, 0);
            }
            P(PrimitiveType.Cube, t, new Vector3(0, -0.095f, -0.05f), new Vector3(0.1f, 0.01f, 0.006f), dark);
            P(PrimitiveType.Cube, t, new Vector3(-0.055f, -0.082f, -0.05f), new Vector3(0.02f, 0.01f, 0.006f), dark).transform.localRotation = Quaternion.Euler(0, 0, -40);
            P(PrimitiveType.Cube, t, new Vector3(0.055f, -0.082f, -0.05f), new Vector3(0.02f, 0.01f, 0.006f), dark).transform.localRotation = Quaternion.Euler(0, 0, 40);
            P(PrimitiveType.Cube, t, new Vector3(0, 0.0f, 0.06f), new Vector3(0.4f, 0.03f, 0.01f), dark);   // strap
        }

        // squeaky dog bone: shaft with two knobs at each end
        public static void Bone(Transform t)
        {
            var w = M(new Color(0.96f, 0.93f, 0.82f), 0.5f, 0.15f);
            P(PrimitiveType.Capsule, t, Vector3.zero, new Vector3(0.09f, 0.16f, 0.09f), w).transform.localRotation = Quaternion.Euler(0, 0, 90);
            foreach (float x in new[] { -0.16f, 0.16f })
                foreach (float z in new[] { -0.045f, 0.045f })
                    P(PrimitiveType.Sphere, t, new Vector3(x, 0, z), Vector3.one * 0.1f, w);
        }

        // MX head: pale faceplate on a dark neck stub, glowing visor
        public static void Head(Transform t)
        {
            var white = M(new Color(0.9f, 0.9f, 0.93f), 0.5f);
            var dark = M(new Color(0.05f, 0.05f, 0.07f), 0.8f);
            var cyan = M(new Color(0.2f, 0.95f, 1f), 0.3f, 2.5f);
            P(PrimitiveType.Sphere, t, new Vector3(0, 0.08f, 0), new Vector3(0.3f, 0.34f, 0.3f), white);
            P(PrimitiveType.Cube, t, new Vector3(0, 0.1f, -0.13f), new Vector3(0.24f, 0.08f, 0.06f), dark);
            P(PrimitiveType.Cube, t, new Vector3(0, 0.1f, -0.165f), new Vector3(0.18f, 0.02f, 0.01f), cyan);
            P(PrimitiveType.Cylinder, t, new Vector3(0, -0.12f, 0), new Vector3(0.12f, 0.05f, 0.12f), dark);
        }

        // MX torso: red jacket with white zig-zag trim, dark shoulder joints
        public static void Body(Transform t)
        {
            var red = M(new Color(0.8f, 0.08f, 0.1f), 0.5f);
            var dark = M(new Color(0.05f, 0.05f, 0.07f), 0.8f);
            var white = M(new Color(0.95f, 0.95f, 0.95f), 0.4f);
            P(PrimitiveType.Cube, t, Vector3.zero, new Vector3(0.28f, 0.34f, 0.15f), red);
            P(PrimitiveType.Cube, t, new Vector3(0, 0.04f, -0.076f), new Vector3(0.05f, 0.3f, 0.005f), white);
            P(PrimitiveType.Cube, t, new Vector3(0, -0.14f, 0), new Vector3(0.3f, 0.04f, 0.17f), dark);
            foreach (float x in new[] { -0.17f, 0.17f }) P(PrimitiveType.Sphere, t, new Vector3(x, 0.14f, 0), Vector3.one * 0.1f, dark);
        }

        // power cell: glass canister of glowing cyan fluid between steel caps, terminals on top, hazard band
        public static void Cell(Transform t, Color glow)
        {
            var steel = M(new Color(0.55f, 0.57f, 0.62f), 0.7f, 0f, 0.9f);
            var dark = M(new Color(0.08f, 0.09f, 0.11f), 0.6f);
            var fluid = M(glow, 0.6f, 2.6f);
            var yel = M(new Color(0.95f, 0.75f, 0.1f), 0.5f);
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.2f, 0), new Vector3(0.2f, 0.17f, 0.2f), fluid);
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.02f, 0), new Vector3(0.24f, 0.03f, 0.24f), steel);
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.395f, 0), new Vector3(0.24f, 0.03f, 0.24f), steel);
            for (int i = 0; i < 4; i++) { float a = i * Mathf.PI * 0.5f + 0.4f; P(PrimitiveType.Cube, t, new Vector3(Mathf.Cos(a) * 0.115f, 0.2f, Mathf.Sin(a) * 0.115f), new Vector3(0.02f, 0.34f, 0.02f), steel); }
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.1f, 0), new Vector3(0.245f, 0.018f, 0.245f), yel);
            P(PrimitiveType.Cylinder, t, new Vector3(-0.05f, 0.44f, 0), new Vector3(0.05f, 0.025f, 0.05f), dark);
            P(PrimitiveType.Cylinder, t, new Vector3(0.05f, 0.44f, 0), new Vector3(0.05f, 0.025f, 0.05f), dark);
            P(PrimitiveType.Sphere, t, new Vector3(0, 0.2f, 0), Vector3.one * 0.13f, M(Color.white, 0.3f, 3.2f));
            var l = new GameObject("glow").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.localPosition = new Vector3(0, 0.25f, 0);
            l.type = LightType.Point; l.color = glow; l.range = 2.2f; l.intensity = 0.8f;
        }

        // the Utility Rig: one chest-pack with the magnet gloves, laser pistol and grapple gun clipped on
        public static void Rig(Transform t)
        {
            var body = M(new Color(0.14f, 0.15f, 0.18f), 0.55f, 0f, 0.5f);
            var steel = M(new Color(0.55f, 0.57f, 0.62f), 0.7f, 0f, 0.9f);
            var yel = M(new Color(0.95f, 0.75f, 0.1f), 0.5f);
            var cyan = M(new Color(0.2f, 0.95f, 1f), 0.3f, 3f);
            var blue = M(new Color(0.2f, 0.45f, 0.95f), 0.5f, 0.8f);
            var red = M(new Color(1f, 0.2f, 0.15f), 0.5f, 2.5f);
            P(PrimitiveType.Cube, t, new Vector3(0, 0.12f, 0), new Vector3(0.42f, 0.3f, 0.16f), body);              // pack
            P(PrimitiveType.Cube, t, new Vector3(0, 0.12f, -0.085f), new Vector3(0.3f, 0.2f, 0.01f), M(new Color(0.05f, 0.06f, 0.08f), 0.8f));
            P(PrimitiveType.Sphere, t, new Vector3(0, 0.14f, -0.095f), new Vector3(0.07f, 0.07f, 0.03f), cyan);     // status light
            for (int i = 0; i < 5; i++) P(PrimitiveType.Cube, t, new Vector3(-0.16f + i * 0.08f, 0.275f, 0), new Vector3(0.035f, 0.02f, 0.17f), i % 2 == 0 ? yel : body);
            foreach (float x in new[] { -0.15f, 0.15f })
            {
                P(PrimitiveType.Cube, t, new Vector3(x, 0.12f, 0.0f), new Vector3(0.05f, 0.34f, 0.18f), body);      // straps
                P(PrimitiveType.Cylinder, t, new Vector3(x, 0.32f, -0.02f), new Vector3(0.05f, 0.035f, 0.05f), steel);
            }
            // magnet gloves, hanging off the pack's lower corners
            foreach (float x in new[] { -0.27f, 0.27f })
            {
                P(PrimitiveType.Sphere, t, new Vector3(x, 0.07f, -0.02f), new Vector3(0.14f, 0.09f, 0.17f), blue);
                P(PrimitiveType.Cylinder, t, new Vector3(x, 0.07f, -0.115f), new Vector3(0.07f, 0.012f, 0.07f), steel).transform.localRotation = Quaternion.Euler(90, 0, 0);
                P(PrimitiveType.Cylinder, t, new Vector3(x * 0.8f, 0.02f, 0.02f), new Vector3(0.02f, 0.06f, 0.02f), steel).transform.localRotation = Quaternion.Euler(0, 0, 70f * Mathf.Sign(x));
            }
            // laser pistol (left clip) and grapple gun (right clip)
            P(PrimitiveType.Cube, t, new Vector3(-0.17f, 0.26f, -0.09f), new Vector3(0.05f, 0.07f, 0.17f), steel);
            P(PrimitiveType.Cylinder, t, new Vector3(-0.17f, 0.27f, -0.19f), new Vector3(0.025f, 0.03f, 0.025f), red).transform.localRotation = Quaternion.Euler(90, 0, 0);
            P(PrimitiveType.Cylinder, t, new Vector3(0.17f, 0.26f, -0.09f), new Vector3(0.06f, 0.08f, 0.06f), yel).transform.localRotation = Quaternion.Euler(90, 0, 0);
            for (int i = -1; i <= 1; i++) P(PrimitiveType.Cube, t, new Vector3(0.17f + i * 0.02f, 0.26f, -0.2f), new Vector3(0.008f, 0.008f, 0.07f), steel).transform.localRotation = Quaternion.Euler(0, i * 20f, 0);
            var l = new GameObject("glow").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.localPosition = new Vector3(0, 0.3f, -0.2f);
            l.type = LightType.Point; l.color = new Color(0.3f, 0.95f, 1f); l.range = 2.5f; l.intensity = 0.7f;
        }
    
        // fuse: ceramic cartridge with brass caps, a glowing red element window and a hazard band
        public static void Fuse(Transform t)
        {
            var brass = M(new Color(0.85f, 0.65f, 0.25f), 0.8f, 0f, 1f);
            var cer = M(new Color(0.9f, 0.88f, 0.82f), 0.5f);
            var glow = M(new Color(1f, 0.25f, 0.12f), 0.4f, 3f);
            var dark = M(new Color(0.1f, 0.1f, 0.12f), 0.6f);
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.15f, 0), new Vector3(0.12f, 0.12f, 0.12f), cer);
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.015f, 0), new Vector3(0.14f, 0.015f, 0.14f), brass);
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.03f, 0), new Vector3(0.13f, 0.03f, 0.13f), brass);
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.27f, 0), new Vector3(0.13f, 0.03f, 0.13f), brass);
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.15f, 0), new Vector3(0.125f, 0.045f, 0.125f), glow);
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.1f, 0), new Vector3(0.125f, 0.008f, 0.125f), dark);
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.2f, 0), new Vector3(0.125f, 0.008f, 0.125f), dark);
            var l = new GameObject("glow").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.localPosition = new Vector3(0, 0.2f, 0);
            l.type = LightType.Point; l.color = new Color(1f, 0.3f, 0.15f); l.range = 1.5f; l.intensity = 0.5f;
        }

        // power core: a containment core built from simple shapes - steel cradle and cage, brass end caps,
        // a glowing cyan plasma chamber, copper windings and a hazard band.
        public static void PowerCore(Transform t)
        {
            var steel = M(new Color(0.30f, 0.33f, 0.38f), 0.7f, 0f, 0.85f);
            var dark = M(new Color(0.07f, 0.08f, 0.10f), 0.6f, 0f, 0.5f);
            var brass = M(new Color(0.85f, 0.65f, 0.25f), 0.75f, 0f, 0.9f);
            var copper = M(new Color(0.75f, 0.42f, 0.18f), 0.6f, 0.15f, 0.8f);
            var yel = M(new Color(0.95f, 0.75f, 0.1f), 0.5f, 0.25f);
            var plasma = M(new Color(0.18f, 0.85f, 1f), 0.55f, 2.2f);
            // cradle, lower cap and hazard ring
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.025f, 0), new Vector3(0.32f, 0.025f, 0.32f), dark);
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.065f, 0), new Vector3(0.27f, 0.035f, 0.27f), steel);
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.065f, 0), new Vector3(0.278f, 0.012f, 0.278f), yel);
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.10f, 0), new Vector3(0.22f, 0.018f, 0.22f), brass);
            // the glowing plasma chamber
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.26f, 0), new Vector3(0.17f, 0.155f, 0.17f), plasma);
            // four cage posts around the chamber
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                P(PrimitiveType.Cube, t, new Vector3(Mathf.Cos(a) * 0.10f, 0.26f, Mathf.Sin(a) * 0.10f), new Vector3(0.022f, 0.30f, 0.022f), steel);
            }
            // three copper windings
            for (int i = 0; i < 3; i++)
                P(PrimitiveType.Cylinder, t, new Vector3(0, 0.14f + i * 0.12f, 0), new Vector3(0.205f, 0.012f, 0.205f), copper);
            // top cap, hazard band and terminal
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.44f, 0), new Vector3(0.27f, 0.035f, 0.27f), steel);
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.44f, 0), new Vector3(0.278f, 0.012f, 0.278f), yel);
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.485f, 0), new Vector3(0.10f, 0.025f, 0.10f), brass);
            P(PrimitiveType.Sphere, t, new Vector3(0, 0.52f, 0), new Vector3(0.06f, 0.05f, 0.06f), plasma);
            foreach (float x in new[] { -0.075f, 0.075f })
                P(PrimitiveType.Cylinder, t, new Vector3(x, 0.485f, 0), new Vector3(0.028f, 0.03f, 0.028f), dark);
            var l = new GameObject("glow").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.localPosition = new Vector3(0, 0.27f, 0);
            l.type = LightType.Point; l.color = new Color(0.3f, 0.9f, 1f); l.range = 1.8f; l.intensity = 0.8f;
        }

        // battery: big D-cell, yellow wrap with a bolt, steel cap and nub
        public static void Battery(Transform t)
        {
            var steel = M(new Color(0.65f, 0.67f, 0.7f), 0.7f, 0f, 0.9f);
            var wrap = M(new Color(1f, 0.82f, 0.1f), 0.5f, 0.3f);
            var blk = M(new Color(0.08f, 0.08f, 0.09f), 0.5f);
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.14f, 0), new Vector3(0.14f, 0.13f, 0.14f), wrap);
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.015f, 0), new Vector3(0.145f, 0.015f, 0.145f), steel);
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.285f, 0), new Vector3(0.145f, 0.015f, 0.145f), blk);
            P(PrimitiveType.Cylinder, t, new Vector3(0, 0.31f, 0), new Vector3(0.05f, 0.015f, 0.05f), steel);
            P(PrimitiveType.Cube, t, new Vector3(0, 0.14f, -0.072f), new Vector3(0.035f, 0.14f, 0.005f), blk);
            var l = new GameObject("glow").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.localPosition = new Vector3(0, 0.2f, 0);
            l.type = LightType.Point; l.color = new Color(1f, 0.85f, 0.3f); l.range = 1.4f; l.intensity = 0.4f;
        }

        // VHS cassette: black shell, white label, two spool windows, a red stripe
        public static void Cassette(Transform t)
        {
            var shell = M(new Color(0.07f, 0.07f, 0.08f), 0.6f);
            var label = M(new Color(0.95f, 0.92f, 0.85f), 0.3f, 0.4f);
            var red = M(new Color(0.8f, 0.1f, 0.15f), 0.4f, 0.6f);
            var win = M(new Color(0.2f, 0.25f, 0.3f), 0.9f);
            P(PrimitiveType.Cube, t, new Vector3(0, 0.03f, 0), new Vector3(0.4f, 0.055f, 0.23f), shell);
            P(PrimitiveType.Cube, t, new Vector3(0, 0.0605f, 0.02f), new Vector3(0.3f, 0.004f, 0.13f), label);
            P(PrimitiveType.Cube, t, new Vector3(0, 0.063f, 0.02f), new Vector3(0.3f, 0.004f, 0.03f), red);
            P(PrimitiveType.Cube, t, new Vector3(0, 0.0605f, -0.075f), new Vector3(0.2f, 0.004f, 0.05f), win);
            P(PrimitiveType.Cube, t, new Vector3(0, 0.03f, -0.118f), new Vector3(0.34f, 0.04f, 0.012f), M(new Color(0.15f, 0.15f, 0.17f), 0.5f));
        }
}
}
