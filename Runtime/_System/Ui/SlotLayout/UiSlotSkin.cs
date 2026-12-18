using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace FlappyTemplate
{
    /// <summary>How one kind of part is drawn: from colours, or from a sprite of the game's own.</summary>
    [Serializable]
    public class SlotFace
    {
        [Tooltip("The game's own art - wood, stone, metal. Give it 9-slice borders in the Sprite Editor: the part it dresses is a different size on every screen. Empty draws the part from the colours below.")]
        public Sprite Sprite;

        [Tooltip("Over the sprite. White leaves it as it was painted.")]
        public Color SpriteTint = Color.white;

        [Tooltip("How thick the sprite's 9-slice borders are drawn. More is thinner.")]
        [Min(0.05f)]
        public float SpriteScale = 1f;

        public Color Fill = Color.grey;

        public Color Border = Color.clear;

        [Min(0f)]
        public float BorderSize;

        [Min(0f)]
        public float Radius = 8f;

        [Tooltip("The lettering and the drawn glyphs on it.")]
        public Color Ink = Color.white;

        public SlotFace()
        {
        }

        public SlotFace(Color fill, Color ink, float radius, float borderSize = 0f, Color border = default)
        {
            Fill = fill;
            Ink = ink;
            Radius = radius;
            BorderSize = borderSize;
            Border = border;
        }
    }

    /// <summary>A picture of the game's own for one of the navbar's buttons.</summary>
    [Serializable]
    public class SlotNavIcon
    {
        public ENavbarButton Kind;
        public Sprite Icon;
    }

    /// <summary>What a <see cref="UiSlotLayout"/> looks like, and nothing else. A game makes one of these and changes whatever
    /// it likes; where things are and how big they are is not in here, so no skin can move anything.</summary>
    [CreateAssetMenu(menuName = "FlappyBet/Slot Skin", fileName = "Slot Skin")]
    public class UiSlotSkin : ScriptableObject
    {
        private static UiSlotSkin fallback;

        /// <summary>Something on this skin was changed in the inspector.</summary>
        public event Action OnChanged;

        [Header("Bars")]
        public SlotFace TopBar = new SlotFace(Hex(0x101318, 0.55f), Hex(0xeceef1), 0f);
        public SlotFace BottomBar = new SlotFace(Hex(0x101318, 0.82f), Hex(0xeceef1), 0f);

        [Header("Outcomes")]
        [Tooltip("The chip the layout comes with. A game with a chip of its own draws that however it likes.")]
        public SlotFace Chip = new SlotFace(Hex(0x1c2128), Hex(0xaab1bb), 15f, 1f, Hex(0x2c333d));

        [Tooltip("The same, for a bet that paid its stake back or more.")]
        public SlotFace ChipWin = new SlotFace(Hex(0x12291b), Hex(0x6fe39a), 15f, 1f, Hex(0x2c6b45));

        [Tooltip("What the bet, Play and Auto are in.")]
        public SlotFace Panel = new SlotFace(Hex(0x1c2128), Hex(0xeceef1), 12f, 1f, Hex(0x2c333d));

        [Header("Buttons")]
        [Tooltip("Auto while it is running.")]
        [UnityEngine.Serialization.FormerlySerializedAs("ChoiceActive")]
        public SlotFace AutoOn = new SlotFace(Hex(0x35c26b), Hex(0x06210f), 8f);

        public SlotFace Play = new SlotFace(Hex(0x35c26b), Hex(0xffffff), 18f, 3f, Hex(0x6fe39a));

        [Tooltip("The badge with the player's free spins, and Play while they are being played.")]
        public SlotFace FreeSpin = new SlotFace(Hex(0xe0a32e), Hex(0x2b1c02), 18f, 3f, Hex(0xf6cf7d));

        [Tooltip("Play while auto is running, when pressing it stops that.")]
        public SlotFace Stop = new SlotFace(Hex(0xd8503f), Hex(0xffffff), 18f, 3f, Hex(0xf0938a));

        [Header("Hotkeys")]
        [Tooltip("The key cap in the corner of a button. A sprite is not used here.")]
        public SlotFace HotkeyMark = new SlotFace(Hex(0x0c0f13), Hex(0xd3d8df), 3.5f, 0.5f, Hex(0x4a5360));

        [Tooltip("The same while its key is being hit.")]
        public SlotFace HotkeyHit = new SlotFace(Hex(0xffd75e), Hex(0x2b1c02), 3.5f, 0.5f, Hex(0xffe9a3));

        [Header("All of them")]
        [Tooltip("How much of a button is left while it cannot be pressed.")]
        [Range(0.1f, 1f)]
        public float DisabledAlpha = 0.45f;

        [Tooltip("Off takes the wave and the dip off every button.")]
        public bool Waves = true;

        [Header("Lettering")]
        [Tooltip("Empty uses TextMeshPro's default.")]
        public TMP_FontAsset Font;

        public Color Caption = Hex(0x98a0ab);

        [Tooltip("The coin's code beside an amount.")]
        public Color Currency = Hex(0x98a0ab);

        public Color Balance = Hex(0xf5f6f8);

        public Color Win = Hex(0x6fe39a);

        [Header("Icons")]
        [Tooltip("Each is drawn when it is left empty, in its button's ink.")]
        public Sprite Lower;
        public Sprite Raise;
        public Sprite PlayIcon;

        [Tooltip("On Play while auto is running.")]
        public Sprite StopIcon;

        [Tooltip("The button the navbar is folded into.")]
        public Sprite Menu;

        [Tooltip("The same while it is open.")]
        public Sprite Close;

        [Tooltip("Drawn in place of the coin's picture from the server.")]
        public Sprite Coin;

        [Header("Navbar")]
        [Tooltip("The menu: its colour, and its lettering's. A sprite is not used here.")]
        public SlotFace NavBar = new SlotFace(Hex(0x15181d), Hex(0xeceef1), 0f);

        [Tooltip("While the window a button opens is on screen.")]
        public Color NavActive = Hex(0x35c26b);

        [Tooltip("Pictures in place of the drawn glyphs, in their own colours.")]
        public List<SlotNavIcon> NavIcons = new List<SlotNavIcon>();

        internal bool Classic => this == fallback;
        internal static Color Accent { get; private set; } = Hex(0xe1e4eb);
        internal static void SetAccent(Color color)
        {
            Accent = color;
            if (fallback == null) return;
            fallback.Play = new SlotFace(Hex(0x202126), color, 48f, 3f, color);
            fallback.FreeSpin = fallback.Stop = fallback.Play;
            fallback.AutoOn = UiSlotParts.Bare(color, 24f);
            fallback.Win = fallback.NavBar.Ink = color;
            fallback.NavActive = Color.Lerp(Popover, color, .14f);
            fallback.Apply();
        }
        internal static readonly Color Popover = Hex(0x191a1e);
        internal static readonly Color Raised = Hex(0x2f3036);

        /// <summary>Classic is the built-in look. An assigned skin keeps its own art and layout.</summary>
        public static UiSlotSkin Default
        {
            get
            {
                if (fallback == null)
                {
                    fallback = CreateInstance<UiSlotSkin>();
                    fallback.name = "Classic";
                    fallback.Waves = false;
                    fallback.DisabledAlpha = .4f;
                    fallback.hideFlags = HideFlags.HideAndDontSave;
                    fallback.Font = Resources.Load<TMP_FontAsset>("SlotClassic/DMSans-ExtraBold");
                    fallback.BottomBar = UiSlotParts.Bare(Color.white, 0f);
                    fallback.Panel.Ink = Color.white;
                    fallback.Currency = Hex(0xc0c2c8);
                    fallback.Play = new SlotFace(Hex(0x202126), Accent, 48f, 3f, Accent);
                    fallback.FreeSpin = new SlotFace(Hex(0x202126), Accent, 48f, 2f, Accent);
                    fallback.Stop = new SlotFace(Hex(0x202126), Accent, 48f, 3f, Accent);
                    fallback.AutoOn = UiSlotParts.Bare(Accent, 24f);
                    fallback.NavBar = new SlotFace(Popover, Accent, 18f);
                    fallback.NavActive = Color.Lerp(Popover, Accent, 0.14f);
                    fallback.Win = Accent;
                    fallback.Caption = Hex(0xe4e3e1);
                    fallback.Balance = Color.white;
                }

                return fallback;
            }
        }

        public Sprite NavIcon(ENavbarButton kind)
        {
            foreach (var icon in NavIcons)
            {
                if (icon != null && icon.Kind == kind)
                    return icon.Icon;
            }

            return null;
        }

        /// <summary>Repaints every layout wearing this skin. For a skin changed from code.</summary>
        public void Apply() => OnChanged?.Invoke();

        void OnValidate() => OnChanged?.Invoke();

        private static Color Hex(int rgb, float alpha = 1f) => new Color(
            ((rgb >> 16) & 0xff) / 255f,
            ((rgb >> 8) & 0xff) / 255f,
            (rgb & 0xff) / 255f,
            alpha);
    }
}
