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
            if (path.Contains("/RL_Sky/"))
            {
                // the skies: full size, joined left to right, and no smaller copies (they'd draw a line down the join)
                var si = (TextureImporter)assetImporter; si.wrapModeU = TextureWrapMode.Repeat; si.wrapModeV = TextureWrapMode.Clamp; si.mipmapEnabled = false; si.maxTextureSize = 4096; si.npotScale = TextureImporterNPOTScale.None;
                si.textureCompression = TextureImporterCompression.CompressedHQ; return;
            }
            if (!path.Contains("/RL_HD/")) return;
            var ti = (TextureImporter)assetImporter;
            // (*_n and *_dn: relief; *_d: the close-up's light and dark, half grey meaning no change, and *_m: roughness and metal: numbers, not colours)
            if (assetPath.EndsWith("_n.png") || assetPath.EndsWith("_n.jpg") || assetPath.EndsWith("_dn.jpg")) ti.textureType = TextureImporterType.NormalMap;
            // (leaves, needles, blades: their small far-off copies keep as much of them solid, or trees thin out to nothing in the distance)
            if (assetPath.EndsWith("blades_a.png") || assetPath.EndsWith("leaf_a.png") || assetPath.EndsWith("needle_a.png") || assetPath.EndsWith("frond_a.png") || assetPath.EndsWith("tuft_a.png")) { ti.alphaIsTransparency = true; ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.42f; }
            if (assetPath.EndsWith("_d.jpg") || assetPath.EndsWith("_m.jpg") || assetPath.EndsWith("_s.png")) ti.sRGBTexture = false;
            ti.wrapMode = TextureWrapMode.Repeat; ti.anisoLevel = 8; ti.mipmapEnabled = true; ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
