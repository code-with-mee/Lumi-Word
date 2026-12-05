using UnityEditor;
using UnityEngine;
public static class TexImport
{
    public static string Run()
    {
        string r = "";
        foreach (var p in new[] { "Assets/_Project/UI/Art/gloss.png", "Assets/_Project/UI/Art/sheen.png" })
        {
            AssetDatabase.ImportAsset(p);
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            ti.textureType = TextureImporterType.Default; ti.mipmapEnabled = false; ti.wrapMode = TextureWrapMode.Clamp;
            ti.alphaIsTransparency = true; ti.npotScale = TextureImporterNPOTScale.None; ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport(); r += p + " ok; ";
        }
        foreach (var f in new[] { "Nunito/Nunito-Bold", "Nunito/Nunito-ExtraBold", "Nunito/Nunito-SemiBold", "Baloo2/Baloo2-Bold", "Baloo2/Baloo2-ExtraBold", "NotoSansKhmer/NotoSansKhmer-SemiBold", "NotoSansKhmer/NotoSansKhmer-Bold" })
            AssetDatabase.ImportAsset("Assets/_Project/Fonts/" + f + ".ttf");
        AssetDatabase.ImportAsset("Assets/_Project/UI/Polish.uss");
        return r;
    }
}
