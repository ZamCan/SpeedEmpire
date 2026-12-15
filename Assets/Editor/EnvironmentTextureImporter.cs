using UnityEditor;
using UnityEngine;

namespace SpeedEmpire.Editor
{
    public sealed class EnvironmentTextureImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Environments/"))
                return;

            TextureImporter importer = (TextureImporter)assetImporter;
            bool asphalt = assetPath.EndsWith("/Asphalt.png");
            importer.textureType = TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.maxTextureSize = asphalt ? 512 : 1024;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.crunchedCompression = true;
            importer.compressionQuality = 75;
            importer.filterMode = FilterMode.Bilinear;
            importer.anisoLevel = 1;
            importer.wrapMode = asphalt ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
        }
    }
}
