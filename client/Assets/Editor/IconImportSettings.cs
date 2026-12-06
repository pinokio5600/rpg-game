using UnityEditor;

namespace Rpg.EditorTools
{
    /// <summary>Resources/Icons(아이템), Resources/UI(버튼) 에 넣은 그림은 자동으로 UI용 Sprite 로 가져온다.</summary>
    public class IconImportSettings : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Icons/") && !assetPath.StartsWith("Assets/Resources/UI/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 256;
        }
    }
}
