// MX Mortem - finds downloaded prefab packs in the project and links them for the game (runs by itself after every import)
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MXMortem.EditorTools
{
    [InitializeOnLoad]
    public static class PropLinksBuilder
    {
        const string HS = "Assets/RetroStyleGames/HorrorSchool/";
        const string OUT = "Assets/MXMortem/Resources/PropLinks.asset";

        // game name -> prefab path
        static readonly string[,] MAP = {
            // furniture (props on the map)
            { "desk", HS + "Furniture/Prefabs/P_RSG_TeacherDesk.prefab" },
            { "sdesk", HS + "Furniture/Prefabs/P_RSG_DoubleDesk.prefab" },
            { "filecab", HS + "Furniture/Prefabs/P_RSG_FilingCabinet.prefab" },
            { "bookshelf", HS + "Furniture/Prefabs/P_RSG_Bookshelf.prefab" },
            { "cubby", HS + "Furniture/Prefabs/P_RSG_CubbyStorage.prefab" },
            // wall fixtures
            { "wall_clock", HS + "WallFixtures/Prefabs/P_RSG_Clock.prefab" },
            { "wall_corkboard", HS + "WallFixtures/Prefabs/P_RSG_CorkBoard.prefab" },
            { "wall_whiteboard", HS + "WallFixtures/Prefabs/P_RSG_Whiteboard.prefab" },
            { "wall_chalkboard", HS + "WallFixtures/Prefabs/P_RSG_Chalkboard.prefab" },
            { "wall_phone", HS + "WallFixtures/Prefabs/P_RSG_Telephone.prefab" },
            { "wall_hooks", HS + "WallFixtures/Prefabs/P_RSG_CoatHooks.prefab" },
            { "wall_extinguisher", HS + "Safety/Prefabs/P_RSG_FireExtinguisher.prefab" },
            { "wall_alarm", HS + "Safety/Prefabs/P_RSG_FireAlarm.prefab" },
            { "wall_exit", HS + "Safety/Prefabs/P_RSG_ExitSign.prefab" },
            // clutter
            { "clutter_backpack", HS + "Props/Prefabs/P_RSG_Backpack.prefab" },
            { "clutter_box", HS + "Props/Prefabs/P_RSG_CardboardBox.prefab" },
            { "clutter_books", HS + "Props/Prefabs/P_RSG_Textbooks.prefab" },
            { "clutter_globe", HS + "Props/Prefabs/P_RSG_Globe.prefab" },
            { "clutter_tote", HS + "Props/Prefabs/P_RSG_StorageTote.prefab" },
            { "clutter_paper", HS + "Props/Prefabs/P_RSG_Paper.prefab" },
            { "clutter_rubble", HS + "Damaged/Prefabs/P_RSG_CeilingRubble.prefab" },
        };

        // realistic surfaces for the factory (Horror School pack)
        static readonly string[,] TEX = {
            { "wall_bc", HS + "Architecture/Textures/T_RSG_PaintedWall_BC.png" },
            { "wall_n", HS + "Architecture/Textures/T_RSG_PaintedWall_N.png" },
            { "floor_bc", HS + "Architecture/Textures/T_RSG_VinylFloorWorn_BC.png" },
            { "floor_n", HS + "Architecture/Textures/T_RSG_VinylFloorWorn_N.png" },
            { "ceil_bc", HS + "Architecture/Textures/T_RSG_CeilingTile_BC.png" },
            { "ceil_n", HS + "Architecture/Textures/T_RSG_CeilingTile_N.png" },
        };

        static PropLinksBuilder() { EditorApplication.delayCall += () => Build(false); }

        [MenuItem("MX Mortem/Relink downloaded props", priority = 20)]
        static void Menu() { Build(true); }

        static void Build(bool verbose)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var names = new List<string>();
            var prefabs = new List<GameObject>();
            for (int i = 0; i < MAP.GetLength(0); i++)
            {
                var g = AssetDatabase.LoadAssetAtPath<GameObject>(MAP[i, 1]);
                if (g == null) continue;
                names.Add(MAP[i, 0]);
                prefabs.Add(g);
                // the game batches props together at runtime, which needs readable meshes
                foreach (var dep in AssetDatabase.GetDependencies(MAP[i, 1], true))
                {
                    var mi = AssetImporter.GetAtPath(dep) as ModelImporter;
                    if (mi != null && !mi.isReadable) { mi.isReadable = true; mi.SaveAndReimport(); }
                }
            }
            var tnames = new List<string>();
            var texs = new List<Texture2D>();
            for (int i = 0; i < TEX.GetLength(0); i++)
            {
                var tx = AssetDatabase.LoadAssetAtPath<Texture2D>(TEX[i, 1]);
                if (tx == null) continue;
                tnames.Add(TEX[i, 0]);
                texs.Add(tx);
            }
            var links = AssetDatabase.LoadAssetAtPath<PropLinks>(OUT);
            if (links == null)
            {
                if (names.Count == 0) return;
                links = ScriptableObject.CreateInstance<PropLinks>();
                AssetDatabase.CreateAsset(links, OUT);
            }
            bool same = links.names != null && links.names.Length == names.Count;
            if (same) for (int i = 0; i < names.Count; i++) if (links.names[i] != names[i] || links.prefabs[i] != prefabs[i]) { same = false; break; }
            if (same && (links.texNames == null || links.texNames.Length != tnames.Count)) same = false;
            if (!same)
            {
                links.names = names.ToArray();
                links.prefabs = prefabs.ToArray();
                links.texNames = tnames.ToArray();
                links.textures = texs.ToArray();
                EditorUtility.SetDirty(links);
                AssetDatabase.SaveAssets();
            }
            if (verbose || !same) Debug.Log("MX Mortem: linked " + names.Count + " downloaded props.");
        }
    }
}
