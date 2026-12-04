// MX Mortem - links to downloaded prefabs that live outside Resources (for example the Horror School pack).
// Filled in automatically in the editor (MX Mortem > Relink downloaded props); the game looks things up by name.
using UnityEngine;

namespace MXMortem
{
    public class PropLinks : ScriptableObject
    {
        public string[] names = new string[0];
        public GameObject[] prefabs = new GameObject[0];
        public string[] texNames = new string[0];
        public Texture2D[] textures = new Texture2D[0];

        static PropLinks inst;
        static bool tried;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { inst = null; tried = false; }

        public static Texture2D Tex(string name)
        {
            if (!tried) { tried = true; inst = Resources.Load<PropLinks>("PropLinks"); }
            if (inst == null || inst.texNames == null) return null;
            for (int i = 0; i < inst.texNames.Length && i < inst.textures.Length; i++)
                if (inst.texNames[i] == name) return inst.textures[i];
            return null;
        }

        public static GameObject Get(string name)
        {
            if (!tried) { tried = true; inst = Resources.Load<PropLinks>("PropLinks"); }
            if (inst == null || inst.names == null) return null;
            for (int i = 0; i < inst.names.Length && i < inst.prefabs.Length; i++)
                if (inst.names[i] == name) return inst.prefabs[i];
            return null;
        }
    }
}
