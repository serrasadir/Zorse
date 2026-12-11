using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace BlobSurvivor.EditorTools
{
    // Tools → Blob.io → Menü Temasını Kur: menü fontlarının TMP asset'leri (Art/UI/Fonts → Resources/UI/Fonts) ve
    // logo/başlık için konturlu materyal. Türkçe dahil karakterler önceden pişirilir, asset statik kalır (git'te kirlenmez);
    // olmayan işaret varsayılan TMP fontuna düşer. Fontlar: Baloo 2 + Nunito (OFL, Google Fonts; Latin alt kümesi).
    internal static class MenuThemeSetup
    {
        private const string Src = "Assets/_Project/Art/UI/Fonts/";
        private const string Dst = "Assets/_Project/Resources/UI/Fonts/";
        private const string Charset =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "ÇçĞğİıÖöŞşÜüÂâÎîÛûÉéÈèÊêÀàÁáÄäÑñ·…–—‘’“”•×÷€₺°±→←";

        [MenuItem("Tools/Blob.io/Menü Temasını Kur")]
        public static void Setup()
        {
            Directory.CreateDirectory(Dst);
            TMP_FontAsset baloo = Make("Baloo2-ExtraBold.ttf", "Baloo2 SDF");
            Make("Nunito-ExtraBold.ttf", "Nunito ExtraBold SDF");
            Make("Nunito-Bold.ttf", "Nunito Bold SDF");

            string matPath = Dst + "Baloo2 SDF Outline.mat";
            AssetDatabase.DeleteAsset(matPath);
            var outline = new Material(baloo.material) { name = "Baloo2 SDF Outline" };
            outline.EnableKeyword(ShaderUtilities.Keyword_Outline);
            outline.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.28f);
            outline.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(0x2A, 0x1B, 0x3D, 0xFF));
            outline.SetFloat(ShaderUtilities.ID_FaceDilate, 0.12f);
            AssetDatabase.CreateAsset(outline, matPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[MenuThemeSetup] OK: 3 font + konturlu materyal");
        }

        private static TMP_FontAsset Make(string ttf, string name)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(Src + ttf);
            if (font == null) throw new FileNotFoundException(Src + ttf);
            string path = Dst + name + ".asset";
            AssetDatabase.DeleteAsset(path);

            TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(font, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);
            fa.name = name;
            AssetDatabase.CreateAsset(fa, path);
            fa.atlasTextures[0].name = name + " Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
            fa.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);

            fa.TryAddCharacters(Charset, out string missing);
            if (!string.IsNullOrEmpty(missing)) Debug.Log($"[MenuThemeSetup] {name}: fontta olmayan: {missing}");
            fa.atlasPopulationMode = AtlasPopulationMode.Static;
            if (TMP_Settings.defaultFontAsset != null)
                fa.fallbackFontAssetTable = new List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return fa;
        }
    }
}
