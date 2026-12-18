# Translations

[← All documentation](../../../)

Classic menu labels and autoplay controls use the same translation rows as the existing windows. Rebuild the three static fallback atlases after changing any translated text.

Every word the player reads, in the language `MainState.Locale` names. One call:

```csharp
label.text = Translator.T("bet_info.payout");
```

There is no file to load, no addressable to wait on and no initialisation step. The strings are dictionaries
compiled into the package; a lookup is two dictionary hits, so calling `T` from `Update` is not a thing to
worry about.

The package's own windows — **Statistics**, **Bet info**, **Fairness** and any `UiWindow` title — already go
through this, so they follow the locale with nothing wired up. See [Strings from a scene](#scene) for how, and
why an existing scene translates without being opened.

*Describes package 1.0.132. Update this file with the code — and **README.html** beside it, which is the same
content laid out for a browser.*

---

## Quick start

1. Put **Ui Translated Text** on a TextMeshPro or a uGUI Text and type a key — `statistics.luck`.
2. Change `StateManager.Inst.MainState.Locale`, from code or from the inspector while the game runs — or
   do nothing, and the server sets it to the player's language when the game connects.
3. The label rewrites itself. So does every other one.

From code, without the component:

```csharp
title.text  = Translator.T("fairness.title");
Translator.Locale = ELocale.de_DE;                  // writes MainState.Locale
Translator.OnLocaleChanged += Redraw;               // your turn to redraw
```

---

## What happens when a string is missing

This is the whole of it, and it is worth reading once:

| The key is in… | You get |
|---|---|
| The current locale | That text |
| Only `en_US` | The **en_US** text — a language that is not finished still reads |
| Neither, in either table | **`untranslated`** |

A key is never shown. `bet_info.payout` on screen is a bug wearing a label's clothes, and a player cannot tell
it from a feature. While a game is being built, name the holes instead:

```csharp
Translator.MissingFormat = "untranslated: {0}";
```

`{0}` is the key. Without it the format is used as it stands, so the default prints the bare word.

---

## The two tables

A lookup asks two tables, in this order, for the current locale — and then asks both again for `en_US`:

1. **What the game added** — `Translator.Add(…)`
2. **What the package ships** — [`Translations.cs`](Translations.cs)

So a game may override a package string, add keys of its own, or fill in a locale the package left out, and
never edit the package to do it — an update walks over `Translations.cs`, and would walk over anything you had
written into it.

```csharp
Translator.Add(ELocale.de_DE, new Dictionary<string, string>
{
    ["shop.title"]     = "Laden",
    ["bet_info.payout"] = "Gewinn",     // overrides the package, in de_DE only
});
```

| Call | Does |
|---|---|
| `Add(locale, key, text)` | One string |
| `Add(locale, entries)` | A whole language at once — the usual way |
| `Remove(locale, key)` | Drops yours; the package's text comes back |
| `Clear()` | Drops everything you added, in every locale |

Adding redraws every listening label, so strings registered after a scene has loaded still land.

---

## Strings from a scene

`T` is for code that knows it is holding a key. A caption typed into an inspector, a `StatisticsRow` title, a
window's `Title` — none of those are known to be keys, and half of them are English text a scene saved months
ago. `Label` is for those:

```csharp
titleText.text = Translator.Label(title);
```

| The string is… | You get |
|---|---|
| A key either table knows — `bet_info.payout` | The translation |
| A **known en_US text** — `"Payout"` | The translation of the key that holds it |
| Neither — `"Winnings"` | The string, exactly as it came in |

The middle row is the one that matters: it is why the package's windows translate without a single scene or
prefab being touched, and why a wording of your own is left alone rather than being replaced or shown as
`untranslated`. Nothing is ever printed as a bare key by `Label` — the worst case is the string you gave it.

The reverse index it reads is built the first time it is needed and dropped whenever strings are added, so a
game that registers its own `en_US` text gets that matched too. Two keys that happen to share an English
wording resolve to whichever was written first; a game's own `en_US` string wins over the package's.

> Use `T` where you control the key and want a missing one to be loud. Use `Label` for anything that came out
> of a scene, a prefab or a game's own data.

---

## Keys

Lower case, `area.thing`. The package ships these:

| Area | Keys |
|---|---|
| `common` | `na`, `hidden`, `nonce`, `client_seed`, `server_seed`, `block_hash`, `server_sha512` |
| `bet_info` | `title`, `profit`, `bet`, `payout`, `player`, `bet_id`, `game`, `time`, `details`, `verify` |
| `fairness` | `title`, `new_client_seed`, `randomize`, `current_pair`, `previous_pair`, `server_sha512`, `bets_made` |
| `statistics` | `title`, `current`, `overall`, `total_wagered`, `counts`, `revenue`, `total_profit`, `luck` |
| `game_history` | `title`, `total_bet_count`, `total_bet_amount`, `total_profit`, `no_bets` |
| `hotkeys` | `title`, `on`, `off`, `none` |
| `sound` | `title`, `effects`, `music` |
| `navbar` | `home` — its other captions are the `title` keys above, since a button named one thing and the dialog it opens named another read as two features |
| `slot` | `bet_amount`, `min`, `max`, `play`, `key_level_down`, `key_level_up`, `all_in`, `yes`, `no`, `free_spins`, `fs_assigned`, `fs_until`, `skip`, `fs_over`, `fs_total`, `ok`, `fs_gone`, `fs_battle`, `auto`, `auto_start`, `stop`, `loss`, `win`, `reset`, `every`, `streak`, `stop_if`, `balance_under`, `balance_over`, `bet_over`, `bets`, `auto_stopped`, `no_funds`, `balance`, `bet_levels`, `simple`, `advanced`, `rounds`, `menu` |

A word that reads the same in two windows is one key under `common`, so a better wording for it is a one-line
change rather than a hunt.

### Adding one to the package

`Translations.cs` is a list of `Row` calls, one per key, **one named argument per language**:

```csharp
Row("shop.buy",
    en_US: "Buy", ru_RU: "Купить", fr_FR: "Acheter", bn_BD: "কিনুন",
    …
    ka_GE: "ყიდვა", hy_AM: "Գնել");
```

Every argument is required, so a key added without a Georgian string **does not compile**. That is the rule the
file exists to enforce: a translation is added for every locale at once, or it is not added. They are named
rather than positional because a row is 22 strings long, and a language shifted by one is a bug nobody would
see until a player did.

---

## Numbers and names in a string

Put the placeholders in the translation, so a language that wants them in the other order can have them there:

```csharp
// "won.line" is "You won {0} on {1}" in en_US
label.text = Translator.Format("won.line", amount, game);
```

A translation with a stray brace in it prints as it stands rather than throwing under a label being drawn.

---

## How a label knows

`MainState.Locale` is a plain field: nothing fires when it is written, whether by the inspector, a language
menu or a server message. So one hidden object — `LocaleWatcher`, made for you when the game starts — reads it
once a frame and raises `Translator.OnLocaleChanged` when it has moved.

One `Update` for the whole system, however many labels are listening: a `UiTranslatedText` does nothing until
that event is raised.

| Member | Means |
|---|---|
| `Translator.Locale` | Get and set `MainState.Locale`. Setting it raises the event at once rather than next frame |
| `Translator.OnLocaleChanged` | Redraw whatever you drew by hand |
| `Translator.Refresh()` | Raise it without the locale having changed — after adding strings, or changing `MissingFormat` |

### The server picks the language

Nothing to call. The platform names the player's language in `SystemDto.Language` — with the init data and
with every system event after it — and `Incoming` writes it to `MainState.Locale` as it arrives, so a game
translates itself the moment it connects. The tag is read any way the platform spells it: `ka`, `ka-GE`,
`ka_GE`, in any case. A region the package did not translate for falls back to the language — `bn-IN` reads
as `bn_BD`, `pt-BR` as `pt_PT` — and a tag nobody can read is warned about once in the console and otherwise
ignored, so the game stays on whatever it was showing, English from a fresh start.

| Member | Means |
|---|---|
| `Translator.FollowServer` | On by default. A game with a language menu of its own turns it off, or the next system event would undo the player's choice |
| `Translator.TryParse(tag, out locale)` | The same reading, for a tag of your own — a query string, a cookie |


### Ui Translated Text

| Field | Means |
|---|---|
| `Key` | What to look up |
| `Prefix`, `Suffix` | Written around the translation, and never translated themselves |
| `Label` | Which label to write into. Empty: this object's, else the first one inside it |

Nothing else on the label is touched — font, size, colour and alignment stay the label's own.

---

## Before shipping a language

```csharp
Debug.Log(string.Join(", ", Translator.Untranslated(ELocale.th_TH)));
```

The keys that have nothing of their own in that locale — the ones being read out of `en_US` instead. Empty
means the language is whole. `Translator.Keys` lists every key both tables know.

---

## Locales

The 22 `ELocale` names, all of them filled in for every key the package ships:

`en_US` `ru_RU` `fr_FR` `bn_BD` `de_DE` `es_ES` `id_ID` `pt_PT` `tr_TR` `vi_VN` `ar_AE` `hi_IN` `th_TH` `ja_JP`
`ko_KR` `zh_CN` `fil_PH` `ur_PK` `fa_IR` `ms_MY` `ka_GE` `hy_AM`

> `ar_AE`, `ur_PK` and `fa_IR` are read right to left. See [Fonts](#fonts) for which languages draw correctly.

---

## Fonts

TextMesh Pro's default font, Liberation Sans, only has Latin, Cyrillic and Vietnamese letters. Anything else draws
as a row of squares, however good the translation is. So the package carries Noto fallback fonts in
`Runtime/_System/Fonts`, and `FontFallbacks` adds them to TMP's global fallback list as the game starts. There is
nothing to set up, and TMP Settings is not touched.

| Language | In Unity's windows |
| --- | --- |
| English, Russian, French, German, Spanish, Portuguese, Indonesian, Malay, Filipino, Turkish, Vietnamese | Correct, with the default font. |
| Georgian, Armenian | Correct, with a fallback font. Checked in a build: Georgian. |
| Japanese, Korean, Chinese | **Shown in English for now.** See below. |
| Arabic, Persian, Urdu | Correct, with a fallback font and `ArabicText`. Checked in a build against the browser's rendering of the same words. |
| Thai | Readable. Checked in a build, not by a native reader. |
| Hindi, Bengali | **Shown in English for now.** TMP would put vowel signs on the wrong side of their consonant and break conjuncts apart, with dotted circles in Bengali. See below. |

> **A font only supplies letters.** Arabic and the Indian scripts also need shaping: choosing each letter's joined
> form, reordering, and building conjuncts. TMP has no shaping step, so Hindi and Bengali are not a font problem and no
> font fixes them. The how-to-play dialog is not affected, because the browser draws it.

### Arabic, Persian and Urdu

`ArabicText` does the shaping these three need, and there is nothing to call. Every label reports when it has been
drawn, and one holding Arabic script is given a converter (`textPreprocessor`) and switched to TMP's right to left mode
in the same frame. So it covers everything a label can show: `Translations.cs`, a game's own `Translator.Add` strings,
player names and text from the server. New translations need no extra work.

- **`label.text` keeps the original string**, so comparing it or looking it up in the translator still works.
- **Numbers and Latin follow the Unicode bidirectional algorithm**, so an amount reads the same as in a browser. `SHA512`
  and `1,000.50` stay whole. Inside Arabic, `-5` draws as `5-`, `50%` as `%50` and `1,000.50 USD` as `USD 1,000.50`, which
  is the standard result rather than a bug. Brackets are swapped to open the right way.
- **Lines wrap properly**, with each line starting from the right.
- **A converter the game gave a label is left alone**, so that label is the game's own to handle.

| Limit | |
| --- | --- |
| Alignment | The text runs right to left, but a label keeps the alignment it was given, and windows are not mirrored. A left-aligned caption stays on the left. |
| Vowel marks | Dropped, because placing them needs the font's positioning data, which TMP only applies to left to right text. Arabic is normally written without them. |
| Kerning | Off for this font, for the same reason. |
| Other alphabets | Letters outside these three languages, such as Pashto's, are not in the table. They draw in the right order, unjoined. |
| The other `SetText` overloads | Format arguments, a char array or a `StringBuilder` skip TMP's converter step, so this text is not joined. Use `.text` or `SetText(string)`. |
| Text fields | A long Arabic value in a `TMP_InputField` is cut off at its start. Typing Arabic into one has not been tested. |
| Selecting and copying | Copying Arabic from a `UiSelectableText` gives the joined forms rather than the original letters. |

### Languages shown in English

When the server names Japanese, Korean, Chinese, Hindi or Bengali, the game shows English, which reads correctly until
these are settled. Japanese, Korean and Chinese have fonts baked down to the characters in `Translations.cs`, so a new
string or one of a game's own would draw as squares. Hindi and Bengali need the shaping TMP does not have.
`Translator.EnglishOnly` is the list, and removing a locale from it turns that language back on:

```csharp
Translator.EnglishOnly.Remove(ELocale.ja_JP);
```

The translations and fonts stay in the package. Asking for one by name still gets it, through `Translator.Locale` or
`Translator.T(ELocale.ja_JP, key)`, so this only decides what following the server does. Text a label gets from elsewhere,
such as a player's name, is not translated, so it can still show squares or misplaced vowel signs. Slides in the how-to-play dialog come from the server in the player's language, and the browser draws them.

### Build size

Measured on this project's WebGL build, Brotli: **14.89 MB without the fallbacks, 15.70 MB with them, so 0.81 MB
more**. Shipping the three CJK fonts whole would add about 14 MB, which is why they are not shipped.

| Fonts | How | In the build |
| --- | --- | --- |
| Georgian, Armenian, Arabic, Devanagari, Bengali, Thai | Dynamic. The font file ships, and any text works. | The font file. |
| Japanese, Korean, Chinese | Baked. One 1024 atlas with only the characters in `Translations.cs`. | The atlas. The font file stays out. |

The three baked atlases also take about 3 MB of memory while the game runs.

> **After changing `Translations.cs`, run Tools → FlappyBet → Rebuild Font Fallbacks**, or a new Japanese, Korean or
> Chinese character draws as a square. A game's own strings in those languages (`Translator.Add`) are not in the
> atlases, so a game with its own CJK text needs a font asset of its own. Rebuilding also lives in the package, so it
> only works where the package is editable.

The fonts are under the SIL Open Font License, in `Runtime/_System/Fonts/OFL.txt`.

---

## Example

`TranslationExample` builds a column of labels — some of the package's keys, one it registers itself, and one
nobody has written so the hole can be seen. **Next Locale** from its context menu cycles the language;
**Log Untranslated** prints what the current one is missing. **Apply Server Tag** reads the tag typed in
the inspector the way `Incoming` reads the server's, to try a spelling.
