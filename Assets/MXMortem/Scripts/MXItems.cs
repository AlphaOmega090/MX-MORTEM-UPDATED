// SESSION QF2 - the real collectable models. Every pickup the game spawns gets the owner's downloaded
// asset (glTFast imports the .glb / .gltf into Resources/Collectables, so it renders with the URP
// shaders the importer makes and never comes out pink). Sized by its own renderer bounds, centred on
// the item, spun and bobbed by UpdateItems, with the old primitive kept as the fallback whenever a
// model is missing - a pickup must never be invisible just because a file did not import.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public static class MXItems
    {
        // type -> (Resources path, drawn size in metres)
        struct Spec
        {
            public string path; public float size;
            public Spec(string p, float s) { path = p; size = s; }
        }

        // part_core is built procedurally in Build(), so only its drawn size lives here
        const float PART_CORE_SIZE = 0.30f;

        static readonly Dictionary<string, Spec> Map = new Dictionary<string, Spec>
        {
            { "card_red",    new Spec("Collectables/SF_keycard_b", 0.09f) },
            { "card_green",  new Spec("Collectables/SF_keycard_b", 0.09f) },
            { "card_yellow", new Spec("Collectables/SF_keycard_b", 0.09f) },
            { "card_blue",   new Spec("Collectables/SF_keycard_b", 0.09f) },
            { "exitkey",     new Spec("Collectables/SF_keycard_a", 0.10f) },
            { "cassette",    new Spec("Collectables/SF_vhs", 0.19f) },
            { "battery",     new Spec("Collectables/SF_battery", 0.05f) },
            { "cell",        new Spec("Collectables/SF_powercell", 0.30f) },
            { "fuse",        new Spec("Collectables/MX_fuse", 0.07f) },
            { "toy",         new Spec("Collectables/rubber_duck_toy/rubber_duck_toy", 0.22f) },
            { "doc",         new Spec("Collectables/clipboard/clipboard", 0.30f) },
            { "note",        new Spec("Collectables/office_notepads/office_notepads", 0.30f) },
            { "part_gear",   new Spec("Collectables/MX_gear", 0.30f) },
            { "part_spring", new Spec("Collectables/MX_spring", 0.28f) },
            { "part_battery",new Spec("Collectables/SF_powercell", 0.16f) },
            { "laser",       new Spec("Technician/Tool_Laser", 0.32f) },
            { "grapple",     new Spec("Technician/Tool_Grapple", 0.30f) },
            { "hands",       new Spec("Technician/Tool_Magnet", 0.30f) }
        };

        public static bool Has(string type) { return Map.ContainsKey(type); }

        // Builds the model under the item and returns the child, or null when there is nothing to draw.
        public static GameObject Build(string type, Transform parent, Color tint, float y = 0.12f)
        {
            GameObject go;
            if (type == "part_core")
            {
                // the Power Core has no downloaded asset: build the containment core from simple shapes and
                // let the normal fit/centre code below seat it on the floor like every other pickup
                go = new GameObject("model_part_core");
                go.transform.SetParent(parent, false);
                CollectModels.PowerCore(go.transform);
            }
            else
            {
                var prefab = Load(type);
                if (prefab == null) return null;
                go = Object.Instantiate(prefab, parent, false);
                go.name = "model_" + type;
                go.transform.localRotation = Quaternion.identity;
            }
            // the imported prefab is whatever size the artist made it: fit the tallest side to the spec
            if (!Bounds(go, out var b)) { Object.Destroy(go); return null; }
            float big = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (big < 1e-4f) { Object.Destroy(go); return null; }
            float k = (type == "part_core" ? PART_CORE_SIZE : Map[type].size) / big;
            go.transform.localScale = Vector3.one * k;
            // centre it on the item and stand it a little above the floor, so it reads as a pickup
            if (Bounds(go, out var b2))
                go.transform.localPosition -= new Vector3(b2.center.x, b2.min.y, b2.center.z) - Vector3.up * y;
            Tint(go, tint);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return go;
        }

        static GameObject Load(string type)
        {
            Spec sp;
            if (!Map.TryGetValue(type, out sp)) return null;
            var p = Resources.Load<GameObject>(sp.path);
            if (p == null && type.StartsWith("card_")) p = Resources.Load<GameObject>("Collectables/SF_keycard_b");
            if (p == null) Debug.Log("MXITEMS missing " + sp.path + " for " + type);
            return p;
        }

        static bool Bounds(GameObject go, out Bounds b)
        {
            b = new Bounds(go.transform.position, Vector3.zero);
            bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return any;
        }

        // the card colours come from CardCol(); an untinted item keeps its own material
        static void Tint(GameObject go, Color c)
        {
            if (c.a <= 0.001f) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                var mats = r.materials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                    else if (m.HasProperty("_Color")) m.SetColor("_Color", c);
                }
                r.materials = mats;
            }
        }
    }
}
