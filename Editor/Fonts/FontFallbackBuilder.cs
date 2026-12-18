using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace FlappyTemplate.Editor
{
    // Makes the font assets FontFallbacks loads, from the Noto files in Runtime/_System/Fonts/Source.
    //
    // Most of them are dynamic: the font file ships in the build and letters are drawn as they are first needed,
    // so any text works, a game's own strings included. These files are small enough for that.
    //
    // Japanese, Korean and Chinese are 17.5 MB of font between them, which would double the size of a build. So
    // those are baked: only the characters in Translations.cs go into an atlas, and the font file stays out of the
    // build. The catch is that a new string can need a new character, so run this menu item after changing
    // Translations.cs. It says in the console if a character did not fit.
    internal static class FontFallbackBuilder
    {
        private const string Root = "Packages/com.biznetx.flappytemplate/Runtime/_System/Fonts/";
        private const string SourceFolder = Root + "Source/";
        private const string AssetFolder = Root + "Resources/FlappyFonts/";

        private const int AtlasSize = 1024;

        // Roomy, because a dynamic atlas grows into a second one if it fills.
        private const int DynamicSampling = 90;
        private const int DynamicPadding = 9;

        // Tighter, because a baked atlas has to hold every character at once: about 170 of them at this size.
        private const int BakedSampling = 64;
        private const int BakedPadding = 6;

        private static readonly (string File, ELocale? Baked)[] Fonts =
        {
            ("NotoSansGeorgian-Regular.ttf", null),
            ("NotoSansArmenian-Regular.ttf", null),
            ("NotoSansArabic-Regular.ttf", null),
            ("NotoSansDevanagari-Regular.ttf", null),
            ("NotoSansBengali-Regular.ttf", null),
            ("NotoSansThai-Regular.ttf", null),
            ("NotoSansJP-Regular.otf", ELocale.ja_JP),
            ("NotoSansKR-Regular.otf", ELocale.ko_KR),
            ("NotoSansSC-Regular.otf", ELocale.zh_CN),
        };

        [MenuItem("Tools/FlappyBet/Rebuild Font Fallbacks")]
        public static void Rebuild()
        {
            foreach (var (file, baked) in Fonts)
                Build(file, baked);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void Build(string file, ELocale? baked)
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>(SourceFolder + file);
            if (source == null)
            {
                Debug.LogError($"Font fallbacks: {SourceFolder + file} did not import as a font.");
                return;
            }

            var path = AssetFolder + System.IO.Path.GetFileNameWithoutExtension(file).Replace("-Regular", "") + " SDF.asset";
            AssetDatabase.DeleteAsset(path);

            var asset = TMP_FontAsset.CreateFontAsset(
                source,
                // Simplified Chinese has more distinct glyphs. Keep it in one 1024 atlas.
                baked == ELocale.zh_CN ? 58 : baked.HasValue ? BakedSampling : DynamicSampling,
                baked.HasValue ? BakedPadding : DynamicPadding,
                GlyphRenderMode.SDFAA,
                AtlasSize,
                AtlasSize,
                AtlasPopulationMode.Dynamic,
                !baked.HasValue
            );

            if (asset == null)
            {
                Debug.LogError($"Font fallbacks: could not make a font asset from {file}.");
                return;
            }

            // TMP applies a font's kerning as if text ran left to right. Arabic's pairs are written for the other
            // direction, so with them on a letter like reh gets pulled back into the one before it.
            if (file.StartsWith("NotoSansArabic"))
                asset.getFontFeatures = false;

            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
            AssetDatabase.AddObjectToAsset(asset.material, asset);

            if (baked.HasValue)
                Bake(asset, baked.Value, file);

            EditorUtility.SetDirty(asset.atlasTexture);
            EditorUtility.SetDirty(asset.material);
            EditorUtility.SetDirty(asset);
        }

        private static void Bake(TMP_FontAsset asset, ELocale locale, string file)
        {
            var characters = Characters(locale);

            asset.TryAddCharacters(characters, out var missing);
            if (!string.IsNullOrEmpty(missing))
                Debug.LogError($"Font fallbacks: {file} could not hold these characters, so they will draw as squares: {missing}");

            // Last, because this is what lets go of the font file and keeps it out of the build.
            asset.atlasPopulationMode = AtlasPopulationMode.Static;

            // Nothing writes to a baked atlas again, and a readable texture keeps a second copy in memory.
            var texture = new SerializedObject(asset.atlasTexture);
            texture.FindProperty("m_IsReadable").boolValue = false;
            texture.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log($"Font fallbacks: baked {characters.Length} characters from {file}.");
        }

        // Latin and digits are left out, since the default font draws those before any fallback is asked.
        private static string Characters(ELocale locale)
        {
            var found = new HashSet<char>();

            foreach (var key in Translations.Keys)
            {
                if (Translations.Find(locale, key, out var text))
                    found.UnionWith(text.Where(c => c > 0x7F && !char.IsWhiteSpace(c)));
            }

            return new string(found.OrderBy(c => c).ToArray());
        }
    }
}
