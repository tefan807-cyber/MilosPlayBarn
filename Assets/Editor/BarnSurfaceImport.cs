using System;
using UnityEditor;
using UnityEngine;

namespace PlayBarn
{
    internal sealed class BarnSurfaceImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/BarnArcade/SurfaceDetail/", StringComparison.Ordinal))
                return;
            var importer = (TextureImporter)assetImporter;
            // The shader unpacks the normal from RGB. Alpha is linear roughness data.
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.mipmapEnabled = true;
        }
    }
}
