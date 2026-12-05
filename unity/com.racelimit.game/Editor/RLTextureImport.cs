using UnityEditor;
using UnityEngine;

namespace RaceLimit.EditorTools
{
    // The high-detail ground textures (Runtime/Resources/RL_HD): the *_n ones are normal maps (surface relief), all of
    // them repeat, get sharp at a slant (anisotropic filtering) and stay at full size.
    class RLTextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/RL_HD/")) return;
            var ti = (TextureImporter)assetImporter;
            if (assetPath.EndsWith("_n.png")) ti.textureType = TextureImporterType.NormalMap;
            ti.wrapMode = TextureWrapMode.Repeat; ti.anisoLevel = 8; ti.mipmapEnabled = true; ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
