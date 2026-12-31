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
            string path = assetPath.Replace('\\', '/');
            if (path.Contains("/RL_Liveries/") || path.Contains("/RL_Tyres/"))
            {
                // the cars' paintwork and tyre markings: full size, so the lettering stays sharp close up
                var li = (TextureImporter)assetImporter; bool tyre = path.Contains("/RL_Tyres/");
                li.wrapMode = tyre ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; li.anisoLevel = 8; li.mipmapEnabled = true; li.maxTextureSize = tyre ? 2048 : 4096; li.textureCompression = TextureImporterCompression.CompressedHQ;
                return;
            }
            if (!path.Contains("/RL_HD/")) return;
            var ti = (TextureImporter)assetImporter;
            // (*_n and *_dn: relief; *_d: the close-up's light and dark, half grey meaning no change, and *_m: roughness and metal: numbers, not colours)
            if (assetPath.EndsWith("_n.png") || assetPath.EndsWith("_n.jpg") || assetPath.EndsWith("_dn.jpg")) ti.textureType = TextureImporterType.NormalMap;
            if (assetPath.EndsWith("_d.jpg") || assetPath.EndsWith("_m.jpg")) ti.sRGBTexture = false;
            ti.wrapMode = TextureWrapMode.Repeat; ti.anisoLevel = 8; ti.mipmapEnabled = true; ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
