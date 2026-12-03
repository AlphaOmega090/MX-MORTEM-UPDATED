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
    }
}
