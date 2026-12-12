using UnityEditor;
namespace FromZero.Editor {
 public sealed class TextureSetup:AssetPostprocessor {
  void OnPreprocessTexture(){if(assetPath.Contains("/Textures/")&&assetPath.EndsWith("-normal.png")){var t=(TextureImporter)assetImporter;t.textureType=TextureImporterType.NormalMap;}}
 }
}
