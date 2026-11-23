// MX Mortem - import settings for downloaded prop models in Resources/Props (materials are made in code by PropFit)
using UnityEditor;

namespace MXMortem
{
    public class PropImport : AssetPostprocessor
    {
        bool Mine { get { return assetPath.Replace('\\', '/').Contains("/Resources/Props/"); } }

        void OnPreprocessModel()
        {
            if (!Mine) return;
            var mi = (ModelImporter)assetImporter;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importAnimation = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.animationType = ModelImporterAnimationType.None;
        }

        void OnPreprocessTexture()
        {
            if (assetPath.Contains("/Resources/Decor/") && assetPath.Contains("_Normal")) ((TextureImporter)assetImporter).textureType = TextureImporterType.NormalMap;
            if (!Mine) return;
            var ti = (TextureImporter)assetImporter;
            if (assetPath.Contains("_nrm")) ti.textureType = TextureImporterType.NormalMap;
            if (assetPath.Contains("colormap") || assetPath.Contains("seat_tex") || assetPath.Contains("curtain_tex")) { ti.filterMode = UnityEngine.FilterMode.Point; ti.mipmapEnabled = false; } // palette colours stay crisp
        }
    }
}
