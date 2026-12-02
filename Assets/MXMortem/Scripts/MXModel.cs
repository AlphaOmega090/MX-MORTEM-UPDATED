// MX Mortem - builds each MX unit out of rounded primitives (placeholder models until real ones are made in Blender)
using UnityEngine;

namespace MXMortem
{
    public static class MXModel
    {
        // Builds the model under parent (feet at the parent's origin, facing +Z). Returns the head transform.
        public static Transform Build(string kind, Transform parent, float scale, Material over)
        {
            // Omega 090 has a real 3D model now
            if (kind == "omega" && over == null)
            {
                var oh = OmegaRig.Build(parent, scale);
                if (oh != null) return Swapped(parent, "omega", oh, scale);
            }
            // Aagar (the beagle) has a real rigged model too, on Omega's skeleton
            if ((kind == "aagar" || kind == "kabob" || kind == "teacher" || kind == "snicker" || OmegaRig.SheetName(kind) != null) && over == null)
            {
                var ah = OmegaRig.Build(parent, scale, kind);
                if (ah != null) return Swapped(parent, kind, ah, scale);
            }
            if ((kind == "pup" || kind == "secbot") && over == null)
            {
                var sh = OmegaRig.BuildStatic(parent, scale, kind);
                if (sh != null) return sh;
            }
            var root = new GameObject("model_" + kind).transform;
            root.SetParent(parent, false);
            root.localScale = Vector3.one * scale;
            Color col = MXData.KindColor(kind);
            Color eye = EyeColor(kind);
            Material body = over ?? MX.Mat(Darker(col, 0.75f), 0.35f);
            Material belly = over ?? MX.Mat(Color.Lerp(col, Color.white, 0.45f), 0.35f);
            Material eyeM = over ?? MX.Mat(eye, 0.5f, 3f);
            Material dark = over ?? MX.Mat(new Color(0.03f, 0.02f, 0.03f), 0.2f);
            Material teeth = over ?? MX.Mat(new Color(0.95f, 0.93f, 0.85f), 0.5f);
            Transform head;

            switch (kind)
            {
                case "secbot":
                    {
                        // Life Co. security bot: a hulking, eyeless machine that "hears" through two sensor horns
                        // and a glowing core in its open ribcage. It is blind and hunts by vibration.
                        var hull = over ?? MX.Mat(new Color(0.11f, 0.17f, 0.19f), 0.45f, 0f, 0.6f);
                        var plate = over ?? MX.Mat(new Color(0.18f, 0.26f, 0.28f), 0.5f, 0f, 0.7f);
                        var glow = over ?? MX.Mat(new Color(0.25f, 1f, 0.9f), 0.5f, 2.5f);
                        root.localScale = Vector3.one * scale * 1.15f;
                        foreach (var lx in new[] { -0.28f, 0.28f })
                        {
                            MX.Prim(PrimitiveType.Capsule, root, new Vector3(lx, 0.45f, 0), new Vector3(0.36f, 0.45f, 0.36f), hull);
                            MX.Prim(PrimitiveType.Cube, root, new Vector3(lx, 0.07f, 0.08f), new Vector3(0.42f, 0.14f, 0.55f), plate);
                        }
                        MX.Prim(PrimitiveType.Cube, root, new Vector3(0, 0.98f, 0), new Vector3(0.8f, 0.3f, 0.5f), plate);
                        MX.Prim(PrimitiveType.Capsule, root, new Vector3(0, 1.55f, -0.05f), new Vector3(1.15f, 0.62f, 0.7f), hull);
                        // open ribcage with the glowing sensor core
                        var core = MX.Prim(PrimitiveType.Sphere, root, new Vector3(0, 1.55f, 0.18f), Vector3.one * 0.34f, glow);
                        core.name = "core";
                        for (int i = 0; i < 4; i++)
                            MX.Prim(PrimitiveType.Cube, root, new Vector3(0, 1.32f + i * 0.15f, 0.36f), new Vector3(0.8f - Mathf.Abs(i - 1.5f) * 0.12f, 0.05f, 0.06f), plate);
                        // glowing seams down the body
                        foreach (var sx in new[] { -0.42f, 0.42f })
                            MX.Prim(PrimitiveType.Cube, root, new Vector3(sx, 1.5f, 0.3f), new Vector3(0.03f, 0.7f, 0.03f), glow);
                        // long heavy arms down to the knees
                        foreach (var ax in new[] { -0.72f, 0.72f })
                        {
                            MX.Prim(PrimitiveType.Sphere, root, new Vector3(ax, 1.95f, -0.05f), Vector3.one * 0.42f, plate);
                            MX.Prim(PrimitiveType.Capsule, root, new Vector3(ax * 1.05f, 1.35f, 0.05f), new Vector3(0.26f, 0.55f, 0.26f), hull);
                            MX.Prim(PrimitiveType.Capsule, root, new Vector3(ax * 1.08f, 0.75f, 0.12f), new Vector3(0.24f, 0.4f, 0.24f), hull);
                            MX.Prim(PrimitiveType.Cube, root, new Vector3(ax * 1.08f, 0.38f, 0.16f), new Vector3(0.3f, 0.22f, 0.34f), plate);
                        }
                        // a wide flat eyeless head with the two sensor horns
                        head = MX.Prim(PrimitiveType.Cube, root, new Vector3(0, 2.28f, 0.05f), new Vector3(0.95f, 0.45f, 0.65f), plate).transform;
                        MX.Prim(PrimitiveType.Cube, head, new Vector3(0, -0.25f, 0.42f), new Vector3(0.7f, 0.12f, 0.2f), hull);
                        MX.Prim(PrimitiveType.Cube, head, new Vector3(0, -0.05f, 0.51f), new Vector3(0.6f, 0.06f, 0.02f), glow);
                        foreach (var hx in new[] { -1f, 1f })
                        {
                            var h1 = MX.Prim(PrimitiveType.Cube, head, new Vector3(hx * 0.55f, 0.35f, 0), new Vector3(0.14f, 0.7f, 0.14f), plate).transform;
                            h1.localRotation = Quaternion.Euler(0, 0, -hx * 35f);
                            var h2 = MX.Prim(PrimitiveType.Cube, head, new Vector3(hx * 0.88f, 0.9f, 0), new Vector3(0.11f, 0.6f, 0.11f), plate).transform;
                            h2.localRotation = Quaternion.Euler(0, 0, -hx * 12f);
                            MX.Prim(PrimitiveType.Sphere, head, new Vector3(hx * 0.95f, 1.22f, 0), Vector3.one * 0.14f, glow);
                        }
                        return head;
                    }
                case "guard":
                    {
                        // a Life Co. security guard: blue uniform, cap, radio
                        var uni = over ?? MX.Mat(new Color(0.12f, 0.18f, 0.35f), 0.3f);
                        var skin = over ?? MX.Mat(new Color(0.85f, 0.68f, 0.52f), 0.3f);
                        foreach (var lx in new[] { -0.14f, 0.14f })
                            MX.Prim(PrimitiveType.Capsule, root, new Vector3(lx, 0.45f, 0), new Vector3(0.2f, 0.45f, 0.2f), uni);
                        MX.Prim(PrimitiveType.Capsule, root, new Vector3(0, 1.25f, 0), new Vector3(0.55f, 0.45f, 0.35f), uni);
                        foreach (var ax in new[] { -0.36f, 0.36f })
                            MX.Prim(PrimitiveType.Capsule, root, new Vector3(ax, 1.2f, 0.05f), new Vector3(0.14f, 0.38f, 0.14f), uni);
                        head = MX.Prim(PrimitiveType.Sphere, root, new Vector3(0, 1.82f, 0), Vector3.one * 0.36f, skin).transform;
                        MX.Prim(PrimitiveType.Cylinder, head, new Vector3(0, 0.38f, 0), new Vector3(1.05f, 0.18f, 1.05f), over ?? MX.Mat(new Color(0.05f, 0.06f, 0.12f)));
                        MX.Prim(PrimitiveType.Cube, head, new Vector3(0, 0.3f, 0.5f), new Vector3(0.9f, 0.06f, 0.5f), over ?? MX.Mat(new Color(0.05f, 0.06f, 0.12f)));
                        MX.Prim(PrimitiveType.Sphere, head, new Vector3(-0.18f, 0.05f, 0.45f), Vector3.one * 0.12f, dark);
                        MX.Prim(PrimitiveType.Sphere, head, new Vector3(0.18f, 0.05f, 0.45f), Vector3.one * 0.12f, dark);
                        MX.Prim(PrimitiveType.Cube, root, new Vector3(0.3f, 1.35f, 0.2f), new Vector3(0.1f, 0.18f, 0.06f), dark);
                        MX.Prim(PrimitiveType.Cylinder, root, new Vector3(0.36f, 0.95f, 0.3f), new Vector3(0.08f, 0.12f, 0.08f), MX.Mat(new Color(1f, 0.95f, 0.7f), 0.5f, 2f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
                        return head;
                    }
                case "pup":
                    {
                        // a small robot dog
                        MX.Prim(PrimitiveType.Capsule, root, new Vector3(0, 0.45f, 0), new Vector3(0.5f, 0.45f, 0.5f), body).transform.localRotation = Quaternion.Euler(90, 0, 0);
                        foreach (var lx in new[] { -0.17f, 0.17f })
                            foreach (var lz in new[] { -0.3f, 0.3f })
                                MX.Prim(PrimitiveType.Cylinder, root, new Vector3(lx, 0.15f, lz), new Vector3(0.1f, 0.15f, 0.1f), body);
                        head = MX.Prim(PrimitiveType.Sphere, root, new Vector3(0, 0.75f, 0.45f), Vector3.one * 0.45f, belly).transform;
                        MX.Prim(PrimitiveType.Cube, head, new Vector3(-0.35f, 0.5f, 0), new Vector3(0.25f, 0.6f, 0.1f), body);
                        MX.Prim(PrimitiveType.Cube, head, new Vector3(0.35f, 0.5f, 0), new Vector3(0.25f, 0.6f, 0.1f), body);
                        Eyes(head, eyeM, 0.2f, 0.12f, 0.45f, 0.16f);
                        MX.Prim(PrimitiveType.Cube, head, new Vector3(0, -0.2f, 0.45f), new Vector3(0.5f, 0.08f, 0.1f), dark);
                        return head;
                    }
                case "sudden":
                    {
                        // a thin grey crawler with long spidery limbs
                        MX.Prim(PrimitiveType.Capsule, root, new Vector3(0, 0.6f, 0), new Vector3(0.35f, 0.5f, 0.35f), body);
                        for (int i = 0; i < 6; i++)
                        {
                            float a = (i - 2.5f) * 32f;
                            var leg = MX.Prim(PrimitiveType.Cube, root, new Vector3(0, 0.6f, 0), new Vector3(0.06f, 0.06f, 1.4f), dark).transform;
                            leg.localRotation = Quaternion.Euler(-20f, a + (i % 2 == 0 ? 0 : 180), 0);
                            leg.localPosition += leg.forward * 0.6f;
                        }
                        head = MX.Prim(PrimitiveType.Sphere, root, new Vector3(0, 1.25f, 0.1f), new Vector3(0.55f, 0.7f, 0.55f), belly).transform;
                        Eyes(head, eyeM, 0.18f, 0.05f, 0.45f, 0.1f);
                        MX.Prim(PrimitiveType.Cube, head, new Vector3(0, -0.25f, 0.46f), new Vector3(0.3f, 0.03f, 0.05f), dark);
                        return head;
                    }
            }

            // humanoid MX: chunky FNAF-like proportions
            float H = 1f;
            if (kind == "exceller") H = 1.35f;
            if (kind == "omega" || kind == "teacher") H = 1.08f;
            if (kind == "kabob") H = 0.95f;
            root.localScale = Vector3.one * scale * H;

            // legs and feet
            foreach (var lx in new[] { -0.2f, 0.2f })
            {
                MX.Prim(PrimitiveType.Capsule, root, new Vector3(lx, 0.42f, 0), new Vector3(0.24f, 0.42f, 0.24f), body);
                MX.Prim(PrimitiveType.Cube, root, new Vector3(lx, 0.06f, 0.06f), new Vector3(0.26f, 0.12f, 0.36f), dark);
            }
            // torso and belly plate
            float bw = kind == "kabob" ? 0.95f : 0.72f;
            MX.Prim(PrimitiveType.Capsule, root, new Vector3(0, 1.2f, 0), new Vector3(bw, 0.55f, 0.55f), body);
            MX.Prim(PrimitiveType.Sphere, root, new Vector3(0, 1.15f, 0.12f), new Vector3(bw * 0.72f, 0.7f, 0.4f), belly);
            // arms, hands
            foreach (var ax in new[] { -1f, 1f })
            {
                var arm = MX.Prim(PrimitiveType.Capsule, root, new Vector3(ax * (bw * 0.55f + 0.12f), 1.15f, 0.05f), new Vector3(0.2f, 0.42f, 0.2f), body).transform;
                arm.localRotation = Quaternion.Euler(-15f, 0, ax * 8f);
                MX.Prim(PrimitiveType.Sphere, root, new Vector3(ax * (bw * 0.55f + 0.16f), 0.72f, 0.18f), Vector3.one * 0.22f, dark);
            }
            // head with a big rounded snout and mouth
            head = MX.Prim(PrimitiveType.Sphere, root, new Vector3(0, 1.95f, 0.02f), new Vector3(0.78f, 0.72f, 0.72f), body).transform;
            MX.Prim(PrimitiveType.Sphere, head, new Vector3(0, -0.22f, 0.32f), new Vector3(0.62f, 0.4f, 0.45f), belly);
            MX.Prim(PrimitiveType.Cube, head, new Vector3(0, -0.28f, 0.53f), new Vector3(0.46f, 0.08f, 0.06f), dark);
            for (int i = 0; i < 5; i++)
                MX.Prim(PrimitiveType.Cube, head, new Vector3(-0.16f + i * 0.08f, -0.24f, 0.55f), new Vector3(0.04f, 0.07f, 0.03f), teeth);
            Eyes(head, eyeM, 0.19f, 0.1f, 0.42f, kind == "exceller" ? 0.13f : 0.15f);

            switch (kind)
            {
                case "omega":
                    foreach (var hx in new[] { -0.28f, 0.28f })
                        MX.Prim(PrimitiveType.Cube, head, new Vector3(hx, 0.5f, -0.05f), new Vector3(0.12f, 0.45f, 0.12f), body).transform.localRotation = Quaternion.Euler(0, 0, hx > 0 ? -18 : 18);
                    break;
                case "teacher":
                    {
                        var hair = over ?? MX.Mat(new Color(0.25f, 0.13f, 0.08f), 0.3f);
                        MX.Prim(PrimitiveType.Sphere, head, new Vector3(-0.48f, 0.15f, -0.1f), Vector3.one * 0.32f, hair);
                        MX.Prim(PrimitiveType.Sphere, head, new Vector3(0.48f, 0.15f, -0.1f), Vector3.one * 0.32f, hair);
                        MX.Prim(PrimitiveType.Cube, head, new Vector3(0, 0.5f, 0), new Vector3(0.9f, 0.05f, 0.9f), dark).transform.localRotation = Quaternion.Euler(0, 45, 0);
                        MX.Prim(PrimitiveType.Cube, head, new Vector3(0, 0.44f, 0), new Vector3(0.45f, 0.12f, 0.45f), dark);
                        var pink = over ?? MX.Mat(new Color(1f, 0.45f, 0.7f), 0.4f);
                        MX.Prim(PrimitiveType.Cube, head, new Vector3(-0.35f, 0.38f, 0.1f), new Vector3(0.22f, 0.14f, 0.08f), pink).transform.localRotation = Quaternion.Euler(0, 0, 25);
                        MX.Prim(PrimitiveType.Cube, head, new Vector3(-0.2f, 0.42f, 0.1f), new Vector3(0.22f, 0.14f, 0.08f), pink).transform.localRotation = Quaternion.Euler(0, 0, -25);
                        var glass = over ?? MX.Mat(new Color(0.95f, 0.95f, 0.9f), 0.6f);
                        MX.Prim(PrimitiveType.Cube, head, new Vector3(0, 0.1f, 0.45f), new Vector3(0.7f, 0.04f, 0.02f), glass);
                        // the teaching stick
                        MX.Prim(PrimitiveType.Cylinder, root, new Vector3(0.62f, 1.0f, 0.35f), new Vector3(0.05f, 0.55f, 0.05f), over ?? MX.Mat(new Color(0.55f, 0.36f, 0.18f))).transform.localRotation = Quaternion.Euler(50, 0, 0);
                    }
                    break;
                case "exceller":
                    for (int i = 0; i < 5; i++)
                        MX.Prim(PrimitiveType.Cube, root, new Vector3(-0.4f + i * 0.2f, 1.55f + Mathf.Abs(i - 2) * -0.05f, -0.35f), new Vector3(0.1f, 0.5f, 0.1f), over ?? MX.Mat(new Color(0.25f, 0.04f, 0.06f))).transform.localRotation = Quaternion.Euler(-35, 0, (i - 2) * 12);
                    break;
                case "kabob":
                    MX.Prim(PrimitiveType.Cylinder, head, new Vector3(0, 0.55f, 0), new Vector3(0.6f, 0.25f, 0.6f), over ?? MX.Mat(Color.white, 0.3f));
                    MX.Prim(PrimitiveType.Sphere, head, new Vector3(0, 0.82f, 0), new Vector3(0.75f, 0.35f, 0.75f), over ?? MX.Mat(Color.white, 0.3f));
                    break;
                case "aagar":
                    MX.Prim(PrimitiveType.Sphere, head, new Vector3(-0.55f, 0.1f, 0), new Vector3(0.15f, 0.55f, 0.4f), body);
                    MX.Prim(PrimitiveType.Sphere, head, new Vector3(0.55f, 0.1f, 0), new Vector3(0.15f, 0.55f, 0.4f), body);
                    break;
                case "tick":
                    {
                        var face = MX.Prim(PrimitiveType.Cylinder, root, new Vector3(0, 1.2f, 0.36f), new Vector3(0.45f, 0.02f, 0.45f), over ?? MX.Mat(new Color(0.95f, 0.92f, 0.8f))).transform;
                        face.localRotation = Quaternion.Euler(90, 0, 0);
                        MX.Prim(PrimitiveType.Cube, root, new Vector3(0, 1.27f, 0.39f), new Vector3(0.03f, 0.15f, 0.01f), dark);
                        MX.Prim(PrimitiveType.Cube, root, new Vector3(0.05f, 1.2f, 0.39f), new Vector3(0.12f, 0.03f, 0.01f), dark);
                    }
                    break;
                case "x":
                    MX.Prim(PrimitiveType.Cube, head, new Vector3(0, 0.05f, 0.47f), new Vector3(0.7f, 0.07f, 0.02f), eyeM).transform.localRotation = Quaternion.Euler(0, 0, 40);
                    MX.Prim(PrimitiveType.Cube, head, new Vector3(0, 0.05f, 0.47f), new Vector3(0.7f, 0.07f, 0.02f), eyeM).transform.localRotation = Quaternion.Euler(0, 0, -40);
                    break;
                case "snicker":
                    MX.Prim(PrimitiveType.Cube, head, new Vector3(0, -0.2f, 0.52f), new Vector3(0.6f, 0.14f, 0.05f), dark);
                    break;
                case "allas":
                    {
                        var pinkb = over ?? MX.Mat(new Color(1f, 0.6f, 0.78f), 0.4f);
                        MX.Prim(PrimitiveType.Cube, head, new Vector3(-0.35f, 0.5f, 0), new Vector3(0.3f, 0.2f, 0.1f), pinkb).transform.localRotation = Quaternion.Euler(0, 0, 30);
                        MX.Prim(PrimitiveType.Cube, head, new Vector3(0.35f, 0.5f, 0), new Vector3(0.3f, 0.2f, 0.1f), pinkb).transform.localRotation = Quaternion.Euler(0, 0, -30);
                    }
                    break;
            }
            return head;
        }

        // SESSION M2: hand the MX its Mixamo body. The OmegaRig that was just built stays as the
        // invisible puppet (logic, colliders, nav, cutscene poses); what you see is the Mixamo rig,
        // and the transform returned to the callers is the one on the visible head.
        static Transform Swapped(Transform parent, string kind, Transform builtHead, float scale = 1f)
        {
            var bod = MXM2Body.Attach(parent, parent != null ? parent.GetComponentInChildren<OmegaRig>() : null, builtHead, kind, scale);
            return bod != null && bod.head != null ? bod.head : builtHead;
        }

        static void Eyes(Transform head, Material m, float x, float y, float z, float size)
        {
            MX.Prim(PrimitiveType.Sphere, head, new Vector3(-x, y, z), Vector3.one * size, m).name = "eye";
            MX.Prim(PrimitiveType.Sphere, head, new Vector3(x, y, z), Vector3.one * size, m).name = "eye";
        }

        static Color Darker(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, 1f); }

        public static Color EyeColor(string kind)
        {
            switch (kind)
            {
                case "omega": return new Color(0.9f, 0.5f, 1f);
                case "snicker": return Color.white;
                case "kabob": return new Color(1f, 0.35f, 0.05f);
                case "hush": return new Color(0.8f, 0.9f, 1f);
                case "tick": return new Color(1f, 0.85f, 0.2f);
                case "x": return new Color(0.3f, 1f, 1f);
                case "echo": return new Color(0.6f, 0.75f, 1f);
                case "aagar": return new Color(0.4f, 0.8f, 1f);
                case "teacher": return new Color(0.4f, 1f, 0.85f);
                case "allas": return new Color(0.3f, 1f, 0.95f);
                case "exceller": return new Color(1f, 0.1f, 0.12f);
                case "sudden": return new Color(0.95f, 0.95f, 0.85f);
            }
            return new Color(1f, 0.8f, 0.4f);
        }
        // Allas after Ly pours mxm over her: silver drips and one burning red eye
        public static void Corrupt(Transform model)
        {
            var drip = MX.Mat(new Color(0.75f, 0.77f, 0.82f), 0.95f, 0.15f, 1f);
            var red = MX.Mat(new Color(1f, 0.1f, 0.1f), 0.5f, 4f);
            foreach (var r in model.GetComponentsInChildren<Renderer>())
                if (r.gameObject.name == "eye") { r.sharedMaterial = red; break; }
            for (int i = 0; i < 9; i++)
            {
                var d = MX.Prim(PrimitiveType.Cylinder, model, new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(1.1f, 2.1f), Random.Range(0.1f, 0.4f)),
                    new Vector3(0.06f, Random.Range(0.15f, 0.4f), 0.06f), drip);
                d.name = "mxm";
            }
        }
    }
}
