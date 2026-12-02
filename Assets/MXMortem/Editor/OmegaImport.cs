// MX Mortem - import settings for humanoid MX models and their animation clips.
using UnityEditor;
using UnityEngine;

namespace MXMortem
{
    public class OmegaImport : AssetPostprocessor
    {
        bool Mine { get { return assetPath.Replace('\\', '/').Contains("/Resources/Omega/"); } }
        bool Poster { get { return assetPath.Replace('\\', '/').Contains("/Resources/Posters/"); } }
        bool IsAnim { get { return assetPath.Replace('\\', '/').Contains("/Resources/Omega/Anims/"); } }

        public override uint GetVersion() { return 4; }   // bump to force a reimport of every Omega model/clip

        void OnPreprocessModel()
        {
            if (!Mine) return;
            var mi = (ModelImporter)assetImporter;
            bool still = assetPath.Contains("/Pup_") || assetPath.Contains("/Secbot_") || assetPath.EndsWith("/Omega090_Final_Rigged.fbx");   // static sheet models and the unrigged Omega 090 export
            mi.animationType = still ? ModelImporterAnimationType.None : ModelImporterAnimationType.Human;
            if (!still)
            {
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                if (!IsAnim)
                {
                    // Keep the full deform rig available for custom jumpscare posing and jaw control.
                    mi.optimizeBones = false;
                    mi.preserveHierarchy = true;
                }
                // FINAL FBXs can replace a different skeleton at the same path; rebuild the avatar map from this file.
                if (!IsAnim && (assetPath.EndsWith("_Final_Rigged.fbx") || assetPath.EndsWith("_Gameplay_Rigged.fbx")))
                    mi.humanDescription = new HumanDescription();
            }
            // our own Blender-keyed clips can overwrite old Mixamo files: if the saved bone map still says
            // "mixamorig:" but this file has no Mixamo bones, wipe the map so Unity maps the skeleton afresh
            if (!still && IsAnim)
            {
                var hd = mi.humanDescription;
                bool oldMixamo = hd.human != null && hd.human.Length > 0 && hd.human[0].boneName.StartsWith("mixamorig");
                if (oldMixamo)
                {
                    var bytes = System.IO.File.ReadAllBytes(assetPath);
                    if (System.Text.Encoding.ASCII.GetString(bytes).IndexOf("mixamorig", System.StringComparison.Ordinal) < 0)
                        mi.humanDescription = new HumanDescription();
                }
            }
            mi.materialImportMode = ModelImporterMaterialImportMode.None; // materials are made in code
            mi.importAnimation = IsAnim;
            mi.importCameras = false;
            mi.importLights = false;
        }

        void OnPreprocessAnimation()
        {
            if (!Mine || !IsAnim) return;
            var mi = (ModelImporter)assetImporter;

            string p = assetPath;
            bool ual = p.Contains("/UAL");   // Quaternius library: many takes in one file, loops are named *_Loop
            bool loop = (p.Contains("Run") || p.Contains("Sneak") || p.Contains("Climb") || p.Contains("MX_")) && !p.Contains("Roar") && !p.Contains("Attack") && !p.Contains("Kill");
            var clips = mi.defaultClipAnimations;
            foreach (var c in clips)
            {
                bool lp = ual ? (c.name.EndsWith("_Loop") || c.takeName.EndsWith("_Loop") || c.takeName.Contains("Scratch")) : loop;
                c.loopTime = lp;
                c.loopPose = lp;
                c.lockRootRotation = true;       // keep turns in the pose
                c.lockRootHeightY = true;        // keep jumps in the pose
                c.lockRootPositionXZ = false;    // travel is dropped: the game moves him
                c.keepOriginalOrientation = !ual && !p.Contains("/MX_");   // the UAL clips are authored facing backwards: line them up with the body so MXs face where they run
                c.keepOriginalPositionY = true;
                c.keepOriginalPositionXZ = true;
            }
            mi.clipAnimations = clips;
        }

        void OnPreprocessTexture()
        {
            if (Poster)
            {
                var pi = (TextureImporter)assetImporter;
                pi.maxTextureSize = 1024;                 // wall posters: crisp at 2.5 m, cheap in a WebGL build
                pi.mipmapEnabled = true;
                pi.textureCompression = TextureImporterCompression.Compressed;
                pi.anisoLevel = 4;
                pi.wrapMode = TextureWrapMode.Clamp;
                pi.npotScale = TextureImporterNPOTScale.None;   // keep the jpg's own proportions: the quads use them
                // the per-platform overrides kept the old 2048 from the generic texture pass: hold them at the poster cap too
                foreach (var target in new[] { "Standalone", "WebGL" })
                {
                    var ps = pi.GetPlatformTextureSettings(target);
                    ps.maxTextureSize = 1024;
                    ps.textureCompression = TextureImporterCompression.Compressed;
                    pi.SetPlatformTextureSettings(ps);
                }
                return;
            }
            if (!Mine) return;
            var ti = (TextureImporter)assetImporter;
            ti.maxTextureSize = assetPath.Contains("face_atlas") ? 4096 : 2048;
            if (assetPath.Contains("face_atlas")) { ti.npotScale = TextureImporterNPOTScale.None; ti.mipmapEnabled = true; ti.filterMode = FilterMode.Trilinear; ti.anisoLevel = 4; ti.textureCompression = TextureImporterCompression.CompressedHQ; }   // smooth at any distance: no shimmer/grain
            if (!assetPath.Contains("face_atlas")) { ti.mipmapEnabled = true; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.anisoLevel = 8; }   // crisp skins, not grainy
        }
    }
}
