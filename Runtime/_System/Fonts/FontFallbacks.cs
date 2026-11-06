using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace FlappyTemplate
{
    // The alphabets TextMesh Pro's default font does not have. Liberation Sans draws Latin, Cyrillic and
    // Vietnamese and nothing else, so every other language the package translates into came out as a row of
    // squares, because the translated text was fine and the font had no letters for it.
    //
    // There is nothing to set up. The fonts sit in the package's Resources and this adds them to TMP's global
    // fallback list as the game starts, so every label in the game finds them. It is done here rather than in
    // TMP Settings because that file belongs to the project and not to the package: a game taking this package
    // would otherwise have to wire the fonts up itself.
    //
    // A font only fixes missing letters. TMP does not join or reorder them, so Arabic, Persian and Urdu also go through
    // ArabicText, and Hindi and Bengali would still draw wrongly, which is why they show English. See
    // Translations/README.md.
    public static class FontFallbacks
    {
        private const string Folder = "FlappyFonts";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            var settings = TMP_Settings.instance;
            if (settings == null)
                return;

            var fallbacks = TMP_Settings.fallbackFontAssets ?? new List<TMP_FontAsset>();
            var fonts = Resources.LoadAll<TMP_FontAsset>(Folder);

            // By name, because LoadAll promises no order and the first font holding a character is the one that
            // draws it. The order decides how a Han character shared by Japanese and Chinese looks.
            Array.Sort(fonts, (a, b) => string.CompareOrdinal(a.name, b.name));

            foreach (var font in fonts)
            {
                // The list outlives a play session in the editor when the domain reload is skipped.
                if (!fallbacks.Contains(font))
                    fallbacks.Add(font);
            }

            TMP_Settings.fallbackFontAssets = fallbacks;
        }
    }
}
