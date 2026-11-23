// MX Mortem - import settings for Omega 090's model and his Mixamo animations (Humanoid, so any Mixamo animation fits his skeleton)
using UnityEditor;
using UnityEngine;

namespace MXMortem
{
    public class OmegaImport : AssetPostprocessor
    {
        bool Mine { get { return assetPath.Replace('\\', '/').Contains("/Resources/Omega/"); } }
        bool IsAnim { get { return assetPath.Replace('\\', '/').Contains("/Resources/Omega/Anims/"); } }

        void OnPreprocessModel()
        {
            if (!Mine) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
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
            bool loop = p.Contains("Run") || p.Contains("Sneak") || p.Contains("Climb");
            var clips = mi.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.loopTime = loop;
                c.loopPose = loop;
                c.lockRootRotation = true;       // keep turns in the pose
                c.lockRootHeightY = true;        // keep jumps in the pose
                c.lockRootPositionXZ = false;    // travel is dropped: the game moves him
                c.keepOriginalOrientation = true;
                c.keepOriginalPositionY = true;
                c.keepOriginalPositionXZ = true;
            }
            mi.clipAnimations = clips;
        }

        void OnPreprocessTexture()
        {
            if (!Mine) return;
            var ti = (TextureImporter)assetImporter;
            ti.maxTextureSize = assetPath.Contains("face_atlas") ? 4096 : 2048;
            if (assetPath.Contains("face_atlas")) { ti.npotScale = TextureImporterNPOTScale.None; ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.CompressedHQ; }
            if (!assetPath.Contains("face_atlas")) { ti.mipmapEnabled = true; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.anisoLevel = 8; }   // crisp skins, not grainy
        }
    }
}
