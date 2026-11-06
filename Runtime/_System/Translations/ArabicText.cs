using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

namespace FlappyTemplate
{
    // Makes Arabic, Persian and Urdu readable in TextMesh Pro, which has no shaping step of its own. Left alone it
    // draws each letter in its standalone form, in the order the string holds them, left to right.
    //
    // There is nothing to call. Every label reports when it has been drawn, and one holding Arabic script is given
    // this converter and put into TMP's right to left mode. So it covers everything a label can show: Translations.cs,
    // a game's own Translator.Add strings, player names and text from the server. label.text keeps the original
    // string, so comparing it, or looking it up in the translator, still works.
    //
    // The conversion does what a shaping engine would do for these three languages:
    //
    // - Joining: each letter becomes the form for its position, using Unicode's presentation forms.
    //   Noto Sans Arabic has them all for these alphabets. Lam followed by alef becomes the one ligature that is
    //   required rather than decorative.
    // - Direction: TMP's right to left mode lays characters out from the right, so Arabic runs stay in string order.
    //   Numbers and Latin such as SHA512 still read left to right, so those runs are reversed to come out correct.
    //   Which characters belong to such a run follows the Unicode bidirectional algorithm, so an amount reads the same
    //   as it does in a browser. Brackets are swapped, since a "(" in a right to left sentence has to open the other way.
    //
    // Two limits. Vowel marks are dropped, because placing them needs the font's positioning data, which TMP applies
    // for left to right text only (that same data is why kerning is off for this font, see FontFallbackBuilder). Arabic
    // is normally written without them. Hindi and Bengali are not covered, because they have no presentation forms.
    public static class ArabicText
    {
        private readonly struct Forms
        {
            public readonly char Isolated;
            public readonly char Final;
            public readonly char Initial;
            public readonly char Medial;

            public Forms(int isolated, int final, int initial, int medial)
            {
                Isolated = (char)isolated;
                Final = (char)final;
                Initial = (char)initial;
                Medial = (char)medial;
            }

            // Whether the next letter can attach to this one. Some letters, such as alef, only connect backwards.
            public bool JoinsNext => Initial != 0;

            // Whether this letter can attach to the one before it. Hamza stands alone.
            public bool JoinsPrevious => Final != 0;
        }

        private sealed class Converter : ITextPreprocessor
        {
            public string PreprocessText(string text) => Shape(text);
        }

        private const char Lam = 'ل';

        private static readonly Converter Shared = new Converter();

        // Generated from Unicode's decompositions and checked against the font. Isolated, final, initial, medial,
        // with 0 where the letter has no such form because it does not connect on that side.
        private static readonly Dictionary<char, Forms> Letters = new Dictionary<char, Forms>
        {
            { 'ء', new Forms(0xFE80, 0x0000, 0x0000, 0x0000) },
            { 'آ', new Forms(0xFE81, 0xFE82, 0x0000, 0x0000) },
            { 'أ', new Forms(0xFE83, 0xFE84, 0x0000, 0x0000) },
            { 'ؤ', new Forms(0xFE85, 0xFE86, 0x0000, 0x0000) },
            { 'إ', new Forms(0xFE87, 0xFE88, 0x0000, 0x0000) },
            { 'ئ', new Forms(0xFE89, 0xFE8A, 0xFE8B, 0xFE8C) },
            { 'ا', new Forms(0xFE8D, 0xFE8E, 0x0000, 0x0000) },
            { 'ب', new Forms(0xFE8F, 0xFE90, 0xFE91, 0xFE92) },
            { 'ة', new Forms(0xFE93, 0xFE94, 0x0000, 0x0000) },
            { 'ت', new Forms(0xFE95, 0xFE96, 0xFE97, 0xFE98) },
            { 'ث', new Forms(0xFE99, 0xFE9A, 0xFE9B, 0xFE9C) },
            { 'ج', new Forms(0xFE9D, 0xFE9E, 0xFE9F, 0xFEA0) },
            { 'ح', new Forms(0xFEA1, 0xFEA2, 0xFEA3, 0xFEA4) },
            { 'خ', new Forms(0xFEA5, 0xFEA6, 0xFEA7, 0xFEA8) },
            { 'د', new Forms(0xFEA9, 0xFEAA, 0x0000, 0x0000) },
            { 'ذ', new Forms(0xFEAB, 0xFEAC, 0x0000, 0x0000) },
            { 'ر', new Forms(0xFEAD, 0xFEAE, 0x0000, 0x0000) },
            { 'ز', new Forms(0xFEAF, 0xFEB0, 0x0000, 0x0000) },
            { 'س', new Forms(0xFEB1, 0xFEB2, 0xFEB3, 0xFEB4) },
            { 'ش', new Forms(0xFEB5, 0xFEB6, 0xFEB7, 0xFEB8) },
            { 'ص', new Forms(0xFEB9, 0xFEBA, 0xFEBB, 0xFEBC) },
            { 'ض', new Forms(0xFEBD, 0xFEBE, 0xFEBF, 0xFEC0) },
            { 'ط', new Forms(0xFEC1, 0xFEC2, 0xFEC3, 0xFEC4) },
            { 'ظ', new Forms(0xFEC5, 0xFEC6, 0xFEC7, 0xFEC8) },
            { 'ع', new Forms(0xFEC9, 0xFECA, 0xFECB, 0xFECC) },
            { 'غ', new Forms(0xFECD, 0xFECE, 0xFECF, 0xFED0) },
            { 'ف', new Forms(0xFED1, 0xFED2, 0xFED3, 0xFED4) },
            { 'ق', new Forms(0xFED5, 0xFED6, 0xFED7, 0xFED8) },
            { 'ك', new Forms(0xFED9, 0xFEDA, 0xFEDB, 0xFEDC) },
            { 'ل', new Forms(0xFEDD, 0xFEDE, 0xFEDF, 0xFEE0) },
            { 'م', new Forms(0xFEE1, 0xFEE2, 0xFEE3, 0xFEE4) },
            { 'ن', new Forms(0xFEE5, 0xFEE6, 0xFEE7, 0xFEE8) },
            { 'ه', new Forms(0xFEE9, 0xFEEA, 0xFEEB, 0xFEEC) },
            { 'و', new Forms(0xFEED, 0xFEEE, 0x0000, 0x0000) },
            { 'ى', new Forms(0xFEEF, 0xFEF0, 0xFBE8, 0xFBE9) },
            { 'ي', new Forms(0xFEF1, 0xFEF2, 0xFEF3, 0xFEF4) },

            // Persian.
            { 'پ', new Forms(0xFB56, 0xFB57, 0xFB58, 0xFB59) },
            { 'چ', new Forms(0xFB7A, 0xFB7B, 0xFB7C, 0xFB7D) },
            { 'ژ', new Forms(0xFB8A, 0xFB8B, 0x0000, 0x0000) },
            { 'ک', new Forms(0xFB8E, 0xFB8F, 0xFB90, 0xFB91) },
            { 'گ', new Forms(0xFB92, 0xFB93, 0xFB94, 0xFB95) },
            { 'ی', new Forms(0xFBFC, 0xFBFD, 0xFBFE, 0xFBFF) },

            // Urdu.
            { 'ٹ', new Forms(0xFB66, 0xFB67, 0xFB68, 0xFB69) },
            { 'ڈ', new Forms(0xFB88, 0xFB89, 0x0000, 0x0000) },
            { 'ڑ', new Forms(0xFB8C, 0xFB8D, 0x0000, 0x0000) },
            { 'ں', new Forms(0xFB9E, 0xFB9F, 0x0000, 0x0000) },
            { 'ھ', new Forms(0xFBAA, 0xFBAB, 0xFBAC, 0xFBAD) },
            { 'ہ', new Forms(0xFBA6, 0xFBA7, 0xFBA8, 0xFBA9) },
            { 'ے', new Forms(0xFBAE, 0xFBAF, 0x0000, 0x0000) },
            { 'ۓ', new Forms(0xFBB0, 0xFBB1, 0x0000, 0x0000) },
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            // Removed first because the listener outlives a play session when the domain reload is skipped.
            TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(HandleTextChanged);
            TMPro_EventManager.TEXT_CHANGED_EVENT.Add(HandleTextChanged);
        }

        // Runs after a label has been drawn, and draws it again in the same frame when its text needs converting, so
        // the unconverted version is never seen. Asked again by that redraw, it finds nothing left to do.
        private static void HandleTextChanged(Object changed)
        {
            if (!(changed is TMP_Text label))
                return;

            // A converter the game gave this label is the game's own business.
            if (label.textPreprocessor != null && label.textPreprocessor != Shared)
                return;

            bool arabic = Contains(label.text);
            bool converting = label.textPreprocessor == Shared;

            if (arabic == converting)
                return;

            label.textPreprocessor = arabic ? Shared : null;
            label.isRightToLeftText = arabic;
            label.ForceMeshUpdate();
        }

        /// <summary>Whether a string holds any Arabic script. Cheap, and false for almost all text in most games.</summary>
        public static bool Contains(string text)
        {
            if (string.IsNullOrEmpty(text))
                return false;

            foreach (char c in text)
            {
                if (c >= '؀' && c <= 'ۿ')
                    return true;
            }

            return false;
        }

        /// <summary>The string a right to left label should draw: letters joined, numbers and Latin kept readable.
        /// A string with no Arabic script comes back untouched.</summary>
        public static string Shape(string text)
        {
            return Contains(text) ? Direct(Join(WithoutMarks(text))) : text;
        }

        // ------------------------------------------------------------------ joining

        private static bool IsMark(char c) =>
            (c >= 'ؐ' && c <= 'ؚ') || (c >= 'ً' && c <= 'ٟ') || c == 'ٰ' || (c >= 'ۖ' && c <= 'ۭ');

        private static string WithoutMarks(string text)
        {
            var kept = new StringBuilder(text.Length);

            foreach (char c in text)
            {
                if (!IsMark(c))
                    kept.Append(c);
            }

            return kept.ToString();
        }

        private static string Join(string text)
        {
            var joined = new StringBuilder(text.Length);

            for (int i = 0; i < text.Length; i++)
            {
                int tagEnd = TagEnd(text, i);
                if (tagEnd > i)
                {
                    joined.Append(text, i, tagEnd - i + 1);
                    i = tagEnd;
                    continue;
                }

                char c = text[i];

                // Persian's zero width non-joiner has done its job by now, since a neighbour that is not a letter
                // already stops the join. TMP has no glyph for it and would draw a square.
                if (c == '‌' || c == '‍')
                    continue;

                if (!Letters.TryGetValue(c, out var forms))
                {
                    joined.Append(c);
                    continue;
                }

                bool afterJoiner = Letters.TryGetValue(LetterBefore(text, i), out var previous) && previous.JoinsNext;

                if (c == Lam && i + 1 < text.Length && TryLamAlef(text[i + 1], out char isolated, out char final))
                {
                    joined.Append(afterJoiner ? final : isolated);
                    i++;
                    continue;
                }

                bool beforeJoiner = forms.JoinsNext && Letters.TryGetValue(LetterAfter(text, i), out var next) && next.JoinsPrevious;

                if (afterJoiner && beforeJoiner)
                    joined.Append(forms.Medial);
                else if (afterJoiner && forms.JoinsPrevious)
                    joined.Append(forms.Final);
                else if (beforeJoiner)
                    joined.Append(forms.Initial);
                else
                    joined.Append(forms.Isolated);
            }

            return joined.ToString();
        }

        private static bool TryLamAlef(char alef, out char isolated, out char final)
        {
            switch (alef)
            {
                case 'آ':
                    isolated = 'ﻵ';
                    final = 'ﻶ';
                    return true;
                case 'أ':
                    isolated = 'ﻷ';
                    final = 'ﻸ';
                    return true;
                case 'إ':
                    isolated = 'ﻹ';
                    final = 'ﻺ';
                    return true;
                case 'ا':
                    isolated = 'ﻻ';
                    final = 'ﻼ';
                    return true;
                default:
                    isolated = final = default;
                    return false;
            }
        }

        // Neighbours look through a rich text tag, since colouring a letter should not break the word it is in.
        private static char LetterBefore(string text, int index)
        {
            for (int i = index - 1; i >= 0; i--)
            {
                if (text[i] != '>')
                    return text[i];

                int open = text.LastIndexOf('<', i);
                if (open < 0)
                    return text[i];

                i = open;
            }

            return default;
        }

        private static char LetterAfter(string text, int index)
        {
            for (int i = index + 1; i < text.Length; i++)
            {
                int tagEnd = TagEnd(text, i);
                if (tagEnd <= i)
                    return text[i];

                i = tagEnd;
            }

            return default;
        }

        // Where a rich text tag starting here ends, or -1 when there is no tag here.
        private static int TagEnd(string text, int index)
        {
            if (text[index] != '<')
                return -1;

            for (int i = index + 1; i < text.Length; i++)
            {
                if (text[i] == '>')
                    return i;
                if (text[i] == '<')
                    return -1;
            }

            return -1;
        }

        // ------------------------------------------------------------------ direction

        // The classes of the Unicode bidirectional algorithm that matter here, named as it names them. Following it is
        // what makes an amount read the same here as on the web front, where the browser runs the full version.
        // It has results nobody would guess: inside Arabic, "-5" draws as "5-", "50%" as "%50" and "1-5" as "5-1".
        private enum Bidi : byte
        {
            Tag, // a rich text tag, which draws nothing
            Break, // a line break, where everything starts over
            Letter, // left to right (L)
            Arabic, // right to left (AL)
            Number, // a number whose context does not make it Arabic (EN)
            ArabicNumber, // a number after Arabic letters (AN)
            Sign, // + and - (ES)
            Separator, // , . : / (CS)
            Unit, // % $ and the like (ET)
            Neutral, // spaces and all other punctuation, and what the above become when they fit no rule
        }

        private static Bidi Classify(char c)
        {
            if (c == '\n' || c == '\r')
                return Bidi.Break;
            if ((c >= '0' && c <= '9') || (c >= '۰' && c <= '۹'))
                return Bidi.Number;
            if (c >= '٠' && c <= '٩')
                return Bidi.ArabicNumber;
            if (char.IsLetter(c))
                return (c >= '؀' && c <= 'ۿ') || (c >= 'ﭐ' && c <= '﷿') || (c >= 'ﹰ' && c <= '﻿') ? Bidi.Arabic : Bidi.Letter;

            switch (c)
            {
                case '+':
                case '-':
                    return Bidi.Sign;
                case ',':
                case '.':
                case ':':
                case '/':
                    return Bidi.Separator;
                case '%':
                case '$':
                case '#':
                case '°':
                case '£':
                case '¥':
                case '€':
                case '٪':
                    return Bidi.Unit;
                default:
                    return Bidi.Neutral;
            }
        }

        private static char Mirrored(char c)
        {
            switch (c)
            {
                case '(': return ')';
                case ')': return '(';
                case '[': return ']';
                case ']': return '[';
                case '{': return '}';
                case '}': return '{';
                case '<': return '>';
                case '>': return '<';
                case '«': return '»';
                case '»': return '«';
                default: return c;
            }
        }

        private static Bidi[] Resolve(string text)
        {
            var types = new Bidi[text.Length];

            for (int i = 0; i < text.Length; i++)
            {
                int tagEnd = TagEnd(text, i);
                if (tagEnd > i)
                {
                    for (int j = i; j <= tagEnd; j++)
                        types[j] = Bidi.Tag;

                    i = tagEnd;
                    continue;
                }

                types[i] = Classify(text[i]);
            }

            ResolveNumbers(types);
            ResolveSeparators(types);
            ResolveLetterNumbers(types);
            ResolveNeutrals(types);

            return types;
        }

        // A number takes its kind from the last letter before it: after Arabic letters it is an Arabic number.
        private static void ResolveNumbers(Bidi[] types)
        {
            var last = Bidi.Neutral;

            for (int i = 0; i < types.Length; i++)
            {
                if (types[i] == Bidi.Break)
                    last = Bidi.Neutral;
                else if (types[i] == Bidi.Arabic || types[i] == Bidi.Letter)
                    last = types[i];
                else if (types[i] == Bidi.Number && last == Bidi.Arabic)
                    types[i] = Bidi.ArabicNumber;
            }
        }

        // One separator between two numbers of the same kind is part of the number, as in "1,000.50". A sign only does
        // that for a plain number, and a unit only attaches to a plain number. That is the reason an Arabic number
        // gets no sign or unit of its own. Whatever is left over is ordinary punctuation.
        private static void ResolveSeparators(Bidi[] types)
        {
            for (int i = 1; i < types.Length - 1; i++)
            {
                bool same = types[i - 1] == types[i + 1];

                if (types[i] == Bidi.Separator && same && (types[i - 1] == Bidi.Number || types[i - 1] == Bidi.ArabicNumber))
                    types[i] = types[i - 1];
                else if (types[i] == Bidi.Sign && same && types[i - 1] == Bidi.Number)
                    types[i] = Bidi.Number;
            }

            for (int i = 0; i < types.Length; i++)
            {
                if (types[i] != Bidi.Unit)
                    continue;

                int end = i;
                while (end + 1 < types.Length && types[end + 1] == Bidi.Unit)
                    end++;

                bool attached = (i > 0 && types[i - 1] == Bidi.Number) || (end + 1 < types.Length && types[end + 1] == Bidi.Number);

                for (int j = i; j <= end; j++)
                    types[j] = attached ? Bidi.Number : Bidi.Neutral;

                i = end;
            }

            for (int i = 0; i < types.Length; i++)
            {
                if (types[i] == Bidi.Sign || types[i] == Bidi.Separator)
                    types[i] = Bidi.Neutral;
            }
        }

        // A plain number after a left to right word reads with that word, as in "Round 5".
        private static void ResolveLetterNumbers(Bidi[] types)
        {
            var last = Bidi.Neutral;

            for (int i = 0; i < types.Length; i++)
            {
                if (types[i] == Bidi.Break)
                    last = Bidi.Neutral;
                else if (types[i] == Bidi.Arabic || types[i] == Bidi.Letter)
                    last = types[i];
                else if (types[i] == Bidi.Number && last == Bidi.Letter)
                    types[i] = Bidi.Letter;
            }
        }

        // Punctuation between two left to right pieces reads with them, as in "Bet Now". Everywhere else it follows
        // the sentence. Numbers count as right to left here, which is why "10 20" draws as "20 10".
        private static void ResolveNeutrals(Bidi[] types)
        {
            for (int i = 0; i < types.Length; i++)
            {
                if (types[i] != Bidi.Neutral)
                    continue;

                int before = i - 1;
                while (before >= 0 && types[before] == Bidi.Tag)
                    before--;

                int after = i;
                while (after < types.Length && (types[after] == Bidi.Neutral || types[after] == Bidi.Tag))
                    after++;

                bool between = before >= 0 && types[before] == Bidi.Letter && after < types.Length && types[after] == Bidi.Letter;

                for (int j = i; j < after; j++)
                {
                    if (types[j] == Bidi.Neutral)
                        types[j] = between ? Bidi.Letter : Bidi.Arabic;
                }

                i = after - 1;
            }
        }

        private static bool IsLeftToRight(Bidi type) => type == Bidi.Letter || type == Bidi.Number || type == Bidi.ArabicNumber;

        // TMP's right to left mode lays a string out from the right, so everything right to left stays in order, and
        // only the left to right runs are reversed so that they come out reading the right way. A tag ends a run,
        // since reversing across one would take it apart.
        private static string Direct(string text)
        {
            var types = Resolve(text);
            var directed = new StringBuilder(text.Length);

            for (int i = 0; i < text.Length; i++)
            {
                if (types[i] == Bidi.Tag || types[i] == Bidi.Break)
                {
                    directed.Append(text[i]);
                    continue;
                }

                if (!IsLeftToRight(types[i]))
                {
                    directed.Append(Mirrored(text[i]));
                    continue;
                }

                int end = i;
                while (end + 1 < text.Length && IsLeftToRight(types[end + 1]))
                    end++;

                for (int j = end; j >= i; j--)
                    directed.Append(text[j]);

                i = end;
            }

            return directed.ToString();
        }
    }
}
