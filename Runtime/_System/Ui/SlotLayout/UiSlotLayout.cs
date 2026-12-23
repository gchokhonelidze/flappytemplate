using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FlappyTemplate
{
    // The page of a slot game: the outcomes along the top, and along the bottom one bar with everything else - the menu, the
    // balance, the bet, Play and Auto. The rest of the page is the game's.
    //
    //     layout.OnPlay.AddListener(amount =>
    //     {
    //         layout.BeginRound();
    //         Emitter.Inst.OnBet(new[] { new BetDto { Id = "default", Amount = amount } }, null);
    //     });
    //
    //     layout.EndRound(win);      // the reels have stopped
    //
    // Every game is laid out the same, so a player who has played one knows where everything is in the next. That is the point
    // of it, and it is why there is no field here for where anything goes or how big it is: positions and sizes are the
    // constants below, the rects are driven, and the arrangement is picked from the screen. What a game changes is the skin -
    // UiSlotSkin, colours or sprites for every part - and the picture in the stage.
    //
    //   Row    a desktop, a tablet, or a phone on its side       Stack  a phone held upright
    //
    //   outcomes                                                 outcomes
    //                                                                     stage
    //                          stage
    //                                                                      win
    //                                                            =       ( PLAY )      auto
    //      = | balance    win    [ bet ^v ( PLAY ) auto ]       balance            [ bet ^v ]
    //
    // The navbar is folded into the = and opens up over the game. A press on the bet opens a window with everything about it.
    //
    // Sizes are in page pixels and drawn up to the canvas, so a control is a fingertip on a phone and grows with a big screen.
    [AddComponentMenu("UI/Ui Slot Layout")]
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class UiSlotLayout : MonoBehaviour
    {
        // ------------------------------------------------------------------ the one set of positions

        // The page the sizes below are drawn for. A bigger one is drawn up to.
        private const float PageWidth = 800f;
        private const float PageHeight = 600f;

        // The edge of the page, and between the blocks.
        private const float Margin = 8f;
        private const float BlockGap = 8f;

        private const float TopHeight = 36f;
        private const float TopShare = 0.1f;
        private const float ChipInset = 8f;

        // The tallest an outcome is drawn, how far apart they are, and how long one takes to slide in.
        private const float ChipHeight = 26f;
        private const float ChipGap = 5f;
        private const float ChipSeconds = 0.4f;

        // One bar, in the middle of the page rather than across it, and clear of its edge by what Play needs below. In it, at the right, the group
        // of everything that is pressed to play. Play is taller than the group and stands out of it.
        private const float RowWide = 720f;
        private const float RowBar = 64f;
        private const float RowBottom = 18f;
        private const float RowPad = 8f;
        private const float RowControl = 54f;
        private const float RowPlay = 80f;
        private const float RowAuto = 46f;
        private const float RowBet = 160f;
        private const float RowBalance = 160f;
        private const float RowShare = 0.2f;

        // The same in three lines: the last win, Play between the menu and Auto, and the balance beside the bet.
        private const float StackWin = 32f;
        private const float StackPlay = 96f;
        private const float StackSide = 56f;
        private const float StackLine = 60f;
        private const float StackBet = 178f;
        private const float StackMost = 460f;
        private const float StackShare = 0.34f;

        private const float BadgeSize = 28f;

        private const float MenuButton = 46f;

        // The menu's rows: wide enough for a word beside the picture.
        private const float NavRow = 44f;
        private const float NavWide = 190f;
        private const float NavPadding = 6f;
        private const float NavSpacing = 3f;

        // Under this many page pixels of height it is a phone on its side.
        private const float ShortScreen = 480f;

        // An upright screen this wide is a tablet, and has room for the desktop's bar.
        private const float WideUpright = 760f;

        // ------------------------------------------------------------------ what a game sets

        [Tooltip("Leave empty for Classic with the silver accent and centered phone controls. Assign a Slot Skin for the skinned layout.")]
        [SerializeField]
        private UiSlotSkin skin;

        [Tooltip("Fill in from the socket: the limits, the balance, the outcomes. Off leaves all three to the game.")]
        [SerializeField]
        private bool followState = true;

        [Tooltip("The same keys in every game: Space plays, the up and down arrows step the bet level, B opens the bet, W is Auto, M is the menu and F asks about the free spins.")]
        [SerializeField]
        private bool bindHotkeys = true;

        [Tooltip("The key caps in the corners of the buttons, which light as their keys are hit. Not shown on a touch screen, nor while the player has hotkeys switched off.")]
        [SerializeField]
        private bool showHotkeyMarks = true;

        [Tooltip("Tell the player of the free spins they are given, and let them play or skip them. Off for a game that has none.")]
        [SerializeField]
        private bool offerFreeSpins = true;

        [Tooltip("Write what a chip says into the pill at the top of the bet's sheet when it is opened, so that the two are the same. Off leaves the pill to the game. The sheet is the one on History.")]
        [SerializeField]
        private bool writeResult = true;

        [Tooltip("The Auto button beside Play. Off for a game it makes no sense in. One with something to do between a bet and its win asks Auto.Running and does it, or turns this off.")]
        [SerializeField]
        private bool allowAuto = true;

        [Tooltip("What the player may choose in the auto window. What is not ticked is not there.")]
        [SerializeField]
        private SlotAutoOptions autoOptions = new SlotAutoOptions();

        [Header("Events")]
        [Tooltip("Play was pressed. Carries the whole stake as a BET sends it.")]
        public UnityEvent<string> OnPlay = new UnityEvent<string>();

        /// <summary>Whether this game opts into immediate Classic Play and tap-to-skip. Off by default.</summary>
        public bool PlayOnPointerDown { get; private set; }

        /// <summary>Start on pointer-down and send SkipSpin to this GameObject on a fresh press during
        /// a manual round. Changing the option cancels the hold without interrupting the round.</summary>
        [UnityEngine.Scripting.Preserve]
        public void SetPlayOnPointerDown(bool enabled)
        {
            if (PlayOnPointerDown == enabled) return;
            CancelPlayHold();
            PlayOnPointerDown = enabled;
        }

        [Tooltip("Play was pressed while the player's free spins are being played. The game sends FREESPIN where it would send a BET.")]
        public UnityEvent OnFreeSpin = new UnityEvent();

        [Tooltip("The page was opened in the middle of a round the server is still playing - a reload, in a game with actions of its own between the bet and the win. The game puts its board back from the state and lets the player go on; EndRound ends it as ever.")]
        public UnityEvent OnRoundResumed = new UnityEvent();

        [Tooltip("Auto started, or stopped. It stops with the round in progress still to end.")]
        public UnityEvent<bool> OnAutoChanged = new UnityEvent<bool>();

        [Tooltip("The stake changed. Carries one stake, as a BET sends it.")]
        public UnityEvent<string> OnBetChanged = new UnityEvent<string>();

        [Tooltip("The screen changed and the page is arranged another way - where a game refits its board.")]
        public UnityEvent<ESlotShape> OnShapeChanged = new UnityEvent<ESlotShape>();

        private readonly List<SlotStepper> steppers = new List<SlotStepper>();
        private readonly List<Hotkey> keys = new List<Hotkey>();
        private readonly List<(Hotkey less, Hotkey more)> stepKeys = new();
        private readonly List<OwnKey> ownKeys = new List<OwnKey>();
        private readonly List<UiHotkeyMark> marks = new List<UiHotkeyMark>();
        private readonly List<UiHotkeyMark> ownMarks = new List<UiHotkeyMark>();
        private readonly List<TMP_Text> labels = new List<TMP_Text>();

        private SlotBetBlock betBlock;
        private SlotWinBlock winBlock;
        private SlotPlayBlock playBlock;
        private SlotAutoBlock autoBlock;
        private SlotFreeBadge freeBadge;
        private SlotBalanceBlock balanceBlock;
        private SlotDialog dialog;
        private SlotAutoWindow autoWindow;
        private SlotBetWindow betWindow;

        private RectTransform background;
        private RectTransform stage;
        private RoundedBox topBar;
        private RoundedBox bottomBar;
        private RectTransform outcomes;
        private RectTransform balanceZone;
        private RectTransform navZone;
        private RectTransform menuZone;
        private RectTransform menuShade;
        private Button menuButton;
        private RectTransform betZone;
        private RectTransform winZone;
        private RectTransform playZone;
        private RectTransform autoZone;
        private RectTransform freeZone;
        private RoundedBox divider;
        private RoundedBox group;
        private UiHistory history;
        private UiNavbar navbar;
        private BetInfoSheetWindow sheet;
        private Canvas canvas;

        private class OwnKey
        {
            public KeyCode Key;
            public string Label;
            public Button Button;
        }

        private DrivenRectTransformTracker tracker;

        // Not carried over a script reload in the editor, which keeps a private field wherever it can: the blocks above are not
        // kept, so a flag that was would say they are there - and a kept MainEvents would be a blank one nobody raises.
        [System.NonSerialized]
        private UiSlotSkin watched;

        [System.NonSerialized]
        private MainEvents heard;

        [System.NonSerialized]
        private bool built;

        [System.NonSerialized]
        private bool dirty;

        [System.NonSerialized]
        private bool unswept;

        [System.NonSerialized]
        private Vector3 measured;

        // How wide Classic's balance, bet and win were at a font size of 1 when they were last arranged.
        [System.NonSerialized]
        private Vector3 spans;

        private float navLength;
        private string playCaption;
        private string shownCaption;

        // The round in progress: the results the server has already sent wait in here until the reels have stopped.
        [System.NonSerialized]
        private bool inRound;

        [System.NonSerialized]
        private bool gameModal;

        [System.NonSerialized]
        private bool answered;

        // The server has taken the bet: an error from here on is about something in the round, not the bet being refused.
        [System.NonSerialized]
        private bool accepted;

        // The round was already being played when the page was opened.
        [System.NonSerialized]
        private bool resumed;

        [System.NonSerialized]
        private bool balanceWaiting;

        [System.NonSerialized]
        private bool menuOpen;
        private SlotClassicMenu classicMenu;
        /// <summary>Whether this game should show optional hints. Keep round results and errors visible.</summary>
        public bool ShowGameHints => classicMenu == null || classicMenu.Hints;
        public event System.Action OnGameHintsChanged;

        /// <summary>Effective Classic speed, including a Play hold. 0 is Normal, 1 is Turbo, 2 is Super Turbo.</summary>
        public int SpinSpeed => boostHeld ? 2 : Skin.Classic && classicMenu != null ? classicMenu.SpinSpeed : 0;

        private const double HoldSeconds = .5;
        private double boostAt;
        private int? playPointer;
        private Hotkey playSpace;
        private bool spaceHeld, boostHeld, pointerStopsAuto;
        private int consumedClickFrame = -1;

        // A hold only continues a round that this press requested and the game settled.
        private enum HeldRound { None, Requested, Playing, Settled }
        private HeldRound heldRound;
        private int settledFrame;
        private decimal heldStake;
        private bool heldFree, waitForSpaceRelease;
        private string heldGrant;

        // A game controller mounted on this layout can receive the preference without a
        // dependency on the game assembly. The game owns reel timing and the Auto delay.
        internal void ApplySpinSpeed() => SendMessage("SetSpinSpeed", SpinSpeed, SendMessageOptions.DontRequireReceiver);

        /// <summary>Game-specific rules for the Classic local and editor How to play dialog.</summary>
        public string GameInstructions { get; set; }

        private System.Action<SlotHowToPlayContext> howToPlayContent;
        private bool readingGuide;

        /// <summary>Optional Classic native guide. Set to null to release it and restore the usual viewer.</summary>
        public System.Action<SlotHowToPlayContext> HowToPlayContent
        {
            get => howToPlayContent;
            set
            {
                if (howToPlayContent == value) return;
                howToPlayContent = value;
                // A late response to a previous Classic HTML request must not open over the new guide.
                if (value != null && Application.isPlaying && Skin.Classic)
                    HowToPlay.CancelClassic();
                classicMenu?.ReleaseGuide();
                ConfigureGuide();
            }
        }

        /// <summary>Preferred outer width in page pixels. Classic defaults to 408.</summary>
        public float HowToPlayWidth { get; set; } = 408f;
        /// <summary>Preferred outer height, or zero to fit the document.</summary>
        public float HowToPlayHeight { get; set; }
        /// <summary>Non-scrolling space below the title. Zero hides the fixed header.</summary>
        public float HowToPlayHeaderHeight { get; set; }

        /// <summary>Re-layout the existing guide. A closed guide is laid out the next time it opens.</summary>
        public void RefreshHowToPlay() => classicMenu?.RefreshGuide();

        private void ConfigureGuide()
        {
            if (navbar == null) return;
            navbar.NativeHowToPlay = null;
            if (howToPlayContent != null && Skin.Classic && classicMenu != null && isActiveAndEnabled)
                navbar.NativeHowToPlay = classicMenu.OpenGuide;
        }

        internal void ReadGuide(bool open)
        {
            if (readingGuide == open) return;
            readingGuide = open;
            Hotkeys.BlockGameplay(open);
            if (open) CancelPlayHold();
            SyncKeys();
            if (built && isActiveAndEnabled) Enable();
        }

        internal string CoinCode => currency;
        internal void RefreshHints() => OnGameHintsChanged?.Invoke();
        [System.NonSerialized] private SlotKeyRing menuRing;

        // The round in progress is a free spin.
        [System.NonSerialized]
        private bool freeRound;

        // Free spins have been given and the player is yet to be asked about them.
        [System.NonSerialized]
        private bool toOffer;

        private SlotDialog.Question offer;

        // Auto has asked the game for a bet, and the game has not begun the round yet.
        [System.NonSerialized]
        private bool autoAsked;

        // When auto may ask for the next one.
        [System.NonSerialized]
        private float autoAt;

        // Auto has stopped in the middle of a round: what it made of the stake is undone when that is over.
        [System.NonSerialized]
        private bool restoreBet;

        // What the round in progress costs, for telling a win from a loss.
        [System.NonSerialized]
        private decimal staked;

        private readonly List<HistoryDto> heldBets = new List<HistoryDto>();
        private readonly List<GameHistoryDto> heldRounds = new List<GameHistoryDto>();

        private decimal balance;
        private decimal shownWin;
        private decimal winFrom;
        private float winStart = -1f;
        private string currency;
        private string currencyImage;

        /// <summary>The stake and its limits. Fills itself in from the server.</summary>
        public SlotBet Bet { get; } = new SlotBet();

        /// <summary>What everything looks like. Assign another to change the whole page at once.</summary>
        public UiSlotSkin Skin
        {
            get => skin != null ? skin : UiSlotSkin.Default;
            set
            {
                skin = value;
                Paint();
            }
        }

        /// <summary>How the page is arranged on the screen as it is now.</summary>
        public ESlotShape Shape { get; private set; }

        /// <summary>The whole page, behind everything: the game's backdrop goes in here.</summary>
        public RectTransform Background => background;

        /// <summary>The rect nothing of the page covers: the game goes in here, or a camera is fitted to it.</summary>
        public RectTransform Stage => stage;

        /// <summary>The outcomes. They are drawn with a <see cref="UiSlotChip"/> unless it is given the game's own chip:
        /// <see cref="UiHistory.ElementPrefab"/>.</summary>
        public UiHistory History => history;

        public UiNavbar Navbar => navbar;

        /// <summary>How this game's outcomes are written, on the chips and in a bet's sheet alike: from its Outcome, say. Null
        /// writes what the bet paid, as a multiple of its stake. Set it before there are any, or call History.Refresh.</summary>
        public System.Func<HistoryDto, string> OutcomeText { get; set; }

        /// <summary>A bet's outcome as this game writes it. For a chip or a window of the game's own, so that they say what the
        /// page's own do.</summary>
        public string OutcomeOf(HistoryDto bet)
        {
            if (bet == null)
                return string.Empty;

            return OutcomeText != null ? OutcomeText(bet) ?? string.Empty : UiSlotChip.Text(bet);
        }

        /// <summary>The same of a bet as its sheet has it. One that is on a chip says what the chip says.</summary>
        public string OutcomeOf(TransactionPublic bet)
        {
            if (bet == null)
                return string.Empty;

            return OutcomeOf(AsChip(bet));
        }

        private HistoryDto AsChip(TransactionPublic bet)
        {
            foreach (var shown in history.Items)
            {
                if (shown != null && !string.IsNullOrEmpty(bet.Id) && shown.Id == bet.Id)
                    return shown;
            }

            return new HistoryDto
            {
                Id = bet.Id,
                IPlayerId = bet.IPlayerId,
                IPlayerName = bet.IPlayerName,
                GameName = bet.GameName,
                BetAmount = bet.BetAmount,
                WinAmount = bet.WinAmount,
                Currency = bet.Currency,
                Outcome = bet.Outcome,
                _Outcome = bet._Outcome,
                Info = bet.Info,
                _Info = bet._Info,
                CreatedAt = bet.CreatedAt,
            };
        }

        // The sheet a chip opens, whenever it is given to the strip: a game makes it after the page.
        private void WatchSheet(BetInfoSheetWindow now)
        {
            if (sheet == now)
                return;

            if (sheet != null)
                sheet.OnTransaction.RemoveListener(WriteResult);

            sheet = now;

            if (sheet != null)
                sheet.OnTransaction.AddListener(WriteResult);
        }

        private void WriteResult(TransactionPublic bet)
        {
            if (!writeResult || sheet == null || bet == null)
                return;

            var chip = AsChip(bet);

            // The pill is the chip that was pressed, drawn bigger. A chip of the game's own is for the game to match.
            if (history.ElementPrefab is UiSlotChip)
            {
                var face = UiSlotChip.Payout(chip) >= 1m ? Skin.ChipWin : Skin.Chip;
                bool sprite = face.Sprite != null;
                var style = sheet.Style;
                style.ResultFill = sprite ? Color.clear : face.Fill;
                style.ResultBorder = face.Border;
                style.ResultBorderSize = sprite ? 0f : face.BorderSize * 2f;
                style.ResultTextColor = face.Ink;
                style.ResultTextStyle = FontStyles.Bold;

                sheet.SetResult(OutcomeOf(chip));
                UiSlotParts.Picture(sheet.ResultBox, face);
                return;
            }

            sheet.SetResult(OutcomeOf(chip));
        }

        // Drawn for a finger: a phone either way up.
        private bool Phone => Shape != ESlotShape.Row;

        /// <summary>The menu is open over the game. A press on one of its buttons, or anywhere else, closes it.</summary>
        public bool MenuOpen
        {
            get => menuOpen;
            set
            {
                if (value && (gameModal || readingGuide)) return;
                if (value) CancelPlayHold();
                if (value && Skin.Classic && Auto.Running) StopAuto();
                menuOpen = value;
                menuRing?.Hide();
                ShowMenu();
            }
        }

        /// <summary>Whether a round is being played: between <see cref="BeginRound"/> and <see cref="EndRound"/>.</summary>
        public bool InRound => inRound;

        /// <summary>The player's free spins.</summary>
        public SlotFreeSpins FreeSpins { get; } = new SlotFreeSpins();

        /// <summary>Whether Play spends a free spin. Skipping is only this being off, so the player can come back to them, by the
        /// badge on Play, for as long as there are any.</summary>
        public bool PlayFreeSpins
        {
            get => FreeSpins.Playing;
            set
            {
                if (inRound || Auto.Running)
                    return;

                FreeSpins.Playing = value;
                ShowFreeSpins();
            }
        }

        /// <summary>A layout dialog or a game-owned modal is open. The layout's shortcuts wait.</summary>
        public bool Asking => gameModal || readingGuide || (dialog != null && dialog.IsOpen) || (autoWindow != null && autoWindow.IsOpen) || (betWindow != null && betWindow.IsOpen) || (classicMenu != null && classicMenu.IsOpen);

        /// <summary>Reserve input for the game's own dialog between rounds. The game draws it and its backdrop.
        /// On success call EndGameModal on every dismissal path.</summary>
        public bool TryBeginGameModal()
        {
            if (!Application.isPlaying || !isActiveAndEnabled || !built || inRound || autoAsked || Asking || MenuOpen)
                return false;

            gameModal = true;
            CancelPlayHold();
            StopAuto();
            SyncKeys();
            Enable();
            return true;
        }

        /// <summary>Return input to the bar without restarting Auto or changing the game's Playable flag.</summary>
        public void EndGameModal()
        {
            if (!gameModal)
                return;

            gameModal = false;
            SyncKeys();
            Enable();
        }

        /// <summary>Betting by itself: what the player has chosen, and whether it is running.</summary>
        public SlotAuto Auto { get; } = new SlotAuto();

        /// <summary>What the auto window shows. Change it before it is opened.</summary>
        public SlotAutoOptions AutoOptions => autoOptions;

        /// <summary>Whether there is an Auto at all. Turned off while it is running it stops.</summary>
        public bool AllowAuto
        {
            get => allowAuto;
            set
            {
                allowAuto = value;
                if (!value)
                {
                    StopAuto();
                    autoWindow?.Close();
                }

                // Its key is in the player's list only while there is something for it to press.
                RebindKeys();
            }
        }

        /// <summary>Whether the buttons say which keys press them.</summary>
        public bool ShowHotkeyMarks
        {
            get => Skin.Classic && classicMenu != null ? classicMenu.ShowMarkers : showHotkeyMarks;
            set
            {
                if (Skin.Classic && classicMenu != null)
                    classicMenu.ShowMarkers = value;
                else
                    showHotkeyMarks = value;
                PaintMarks();
            }
        }

        /// <summary>A round may be started. For a game with a reason of its own to wait.</summary>
        public bool Playable { get; set; } = true;

        /// <summary>The line under the triangle on Play: free spins left, say. Null leaves it to the layout, which says how
        /// many stakes the bet is made of when it is more than one.</summary>
        public string PlayCaption
        {
            get => playCaption;
            set => playCaption = value;
        }

        /// <summary>Builds the page under a parent, usually a canvas, and fills it.</summary>
        public static UiSlotLayout Create(Transform parent, string name = "Slot Layout", UiSlotSkin skin = null)
        {
            var created = new GameObject(name, typeof(RectTransform));
            created.SetActive(false);

            var rect = (RectTransform)created.transform;
            if (parent != null)
            {
                rect.SetParent(parent, false);
                created.layer = parent.gameObject.layer;
            }

            UiWindowParts.Stretch(rect, 0f, 0f, 0f, 0f);

            var layout = created.AddComponent<UiSlotLayout>();
            layout.skin = skin;

            created.SetActive(true);
            layout.EnsureBuilt();
            return layout;
        }

        // ------------------------------------------------------------------ the round

        /// <summary>The bet has gone out: nothing can be pressed, the stake comes off the balance, and the results the server
        /// sends wait to be shown.</summary>
        // The server answers with the outcome, the win and the balance with the win in it, all at once and long before a reel
        // has stopped. Shown as they arrive they would tell the player what is about to happen.
        public void BeginRound() => BeginRound(Bet.Total);

        /// <summary>Use the actual total cost for the pending balance and Classic statistics when it differs
        /// from the selected stake. The game sends the request and owns validation.</summary>
        public void BeginRound(decimal cost)
        {
            if (inRound)
                return;
            if (cost < 0m)
                throw new System.ArgumentOutOfRangeException(nameof(cost));

            inRound = true;
            answered = false;
            accepted = false;
            resumed = false;
            freeRound = FreeSpins.Playing;
            autoAsked = false;
            staked = cost;
            if (heldRound == HeldRound.Requested && heldFree == freeRound && (freeRound || cost == heldStake))
                heldRound = HeldRound.Playing;
            else if (spaceHeld || playPointer.HasValue)
                CancelPlayHold();
            dialog?.Close();
            autoWindow?.Close();
            betWindow?.Close();
            MenuOpen = false;
            ShowWin(0m);

            // A free spin costs nothing.
            if (!freeRound && balance > 0m && !string.IsNullOrEmpty(currency))
                DisplayBalance(Bet.Format(System.Math.Max(0m, balance - staked)));
        }

        /// <summary>The round is over on screen: the outcomes, the balance and the win are shown, and Play is back.</summary>
        public void EndRound(decimal win = 0m)
        {
            bool free = freeRound;
            if (inRound && heldRound == HeldRound.Playing)
            {
                heldRound = HeldRound.Settled;
                settledFrame = Time.frameCount;
            }
            bool won = Won(win);
            if (Skin.Classic && inRound && !free && classicMenu != null)
                classicMenu.Record(staked, win);
            Release();
            ShowWin(win);

            if (Auto.Running && !free)
                AutoRound(won);

            if (!free)
                return;

            FreeSpins.Won += win;
            if (!FreeSpins.Any)
                FreeSpinsOver();
        }

        /// <summary>The bet did not go through: everything goes back to what the server last said. Called by the layout itself
        /// when the server answers a bet with an error.</summary>
        public void CancelRound()
        {
            CancelPlayHold();
            bool free = freeRound;
            Release();
            EndAuto(ESlotAutoStop.Error);

            // The spin that was asked for was not there any more.
            if (free && !FreeSpins.Any)
                FreeSpinsGone();
        }

        /// <summary>What the last round won, between the balance and the bet. Nothing clears it.</summary>
        public void ShowWin(decimal win)
        {
            winFrom = shownWin;
            winStart = Application.isPlaying && Skin.Classic && win > 0m && win != shownWin
                ? Time.unscaledTime : -1f;
            shownWin = System.Math.Max(0m, win);
            string value = shownWin > 0m || (Skin.Classic && Bet.Ready) ? Bet.Format(shownWin) : string.Empty;
            winBlock?.Show(Skin.Classic ? SlotClassic.Figure(value) : value);
            Refit();
        }

        private Vector3 Spans => new Vector3(balanceBlock.Span, betBlock.Span, winBlock.Span);

        // Classic's amounts share one size, which follows the number of digits in them.
        private void Refit()
        {
            if (built && Skin.Classic && Spans != spans)
                dirty = true;
        }

        private void Release()
        {
            if (!inRound)
                return;

            inRound = false;
            answered = false;
            accepted = false;
            resumed = false;
            freeRound = false;

            foreach (var bet in heldBets)
                history.Add(bet);
            heldBets.Clear();

            foreach (var round in heldRounds)
                history.Add(round);
            heldRounds.Clear();

            balanceWaiting = false;
            ShowBalance();

            if (restoreBet)
            {
                restoreBet = false;
                Auto.Restore(Bet);
            }
        }

        // The server's own figures where they have come, which are the same whether or not the game hands the win over.
        private bool Won(decimal win)
        {
            decimal stake = staked;
            if (heldBets.Count > 0)
            {
                stake = 0m;
                win = 0m;
                foreach (var bet in heldBets)
                {
                    stake += SlotBet.Parse(bet.BetAmount);
                    win += SlotBet.Parse(bet.WinAmount);
                }
            }

            return win > 0m && win >= stake;
        }

        // ------------------------------------------------------------------ auto

        /// <summary>Starts betting by itself, with what is in <see cref="Auto"/>. The Start of the auto window. False when it
        /// cannot: there is no auto here, a round is being played, or there is no stake.</summary>
        public bool StartAuto()
        {
            if (gameModal || readingGuide || !allowAuto || Auto.Running || inRound || !Bet.Ready || Bet.Amount <= 0m || !Application.isPlaying)
                return false;

            CancelPlayHold();
            // Auto bets the balance: free spins are skipped for it, and are there on the badge when it has stopped.
            FreeSpins.Playing = false;

            Auto.Options = autoOptions;
            Auto.Begin(Bet);
            autoAsked = false;
            restoreBet = false;
            autoAt = 0f;
            autoWindow?.Close();

            if (toOffer)
                SkipForAuto();
            ShowFreeSpins();
            OnAutoChanged.Invoke(true);
            return true;
        }

        /// <summary>No more bets. A round in progress goes on to its end.</summary>
        public void StopAuto() => EndAuto(ESlotAutoStop.Asked);

        private void EndAuto(ESlotAutoStop why, bool restore = true)
        {
            if (!Auto.Running)
                return;

            Auto.End();
            autoAsked = false;

            if (restore && inRound)
                restoreBet = true;
            else if (restore)
                Auto.Restore(Bet);

            string reason = Reason(why);
            if (reason != null)
                Toast(why == ESlotAutoStop.InsufficientFunds ? EToastType.Warning : EToastType.Default, Translator.Format("slot.auto_stopped", Translator.T(reason)));

            OnAutoChanged.Invoke(false);
        }

        // What the player did themselves needs no telling, and an error is told by whoever shows errors.
        private static string Reason(ESlotAutoStop why)
        {
            switch (why)
            {
                case ESlotAutoStop.NumberOfBets: return "slot.rounds";
                case ESlotAutoStop.Loss: return "slot.loss";
                case ESlotAutoStop.Win: return "slot.win";
                case ESlotAutoStop.BalanceUnder: return "slot.balance_under";
                case ESlotAutoStop.BalanceOver: return "slot.balance_over";
                case ESlotAutoStop.BetOver: return "slot.bet_over";
                case ESlotAutoStop.InsufficientFunds: return "slot.no_funds";
                default: return null;
            }
        }

        private void AutoRound(bool won)
        {
            var why = Auto.Round(won, Bet);
            if (why == ESlotAutoStop.None)
                why = Auto.Check(Bet, KnownBalance);

            if (why != ESlotAutoStop.None)
                EndAuto(why);
            else
                autoAt = Time.unscaledTime + autoOptions.Delay;
        }

        private decimal? KnownBalance => string.IsNullOrEmpty(currency) ? (decimal?)null : balance;

        // The next bet, asked of the game the way a press on Play is. Once: a game that begins its round later than that, when
        // the server has taken the bet, is waited for.
        private void RunAuto()
        {
            if (inRound || autoAsked || Asking || !Playable || !Bet.Ready || Time.unscaledTime < autoAt)
                return;

            var why = Auto.Check(Bet, KnownBalance);
            if (why != ESlotAutoStop.None)
            {
                EndAuto(why);
                return;
            }

            autoAsked = true;
            Auto.Made++;
            OnPlay.Invoke(Bet.TotalText);
        }

        private void PressAuto()
        {
            if (Auto.Running)
            {
                StopAuto();
                return;
            }

            if (!allowAuto || inRound || Asking || !Playable || !Bet.Ready)
                return;

            Auto.Options = autoOptions;
            if (!autoOptions.Any)
            {
                StartAuto();
                return;
            }

            MenuOpen = false;
            autoWindow.Open();
            dirty = true;
        }

        private void PressFree()
        {
            if (!inRound && !Auto.Running && !Asking)
                OfferFreeSpins();
        }

        private void PressBet()
        {
            if (inRound || Auto.Running || Asking || !Bet.Ready || FreeSpins.Playing)
                return;

            MenuOpen = false;
            betWindow.Open(currency);
            betWindow.MarkSteps(stepKeys, MarkButton);
            dirty = true;
        }

        // Given while auto is running: told of, and left for the player to turn on afterwards.
        private void SkipForAuto()
        {
            toOffer = false;
            Toast(EToastType.Success, Translator.T("slot.fs_assigned") + " (" + FreeSpins.Left.ToString(CultureInfo.InvariantCulture) + ")");
        }

        /// <summary>Takes a balance, its coin and the coin's picture. The layout does it itself as ON_BALANCE arrives; this is for
        /// a game that has Follow State off. The limits go to <see cref="Bet"/>, and the outcomes to <see cref="History"/>.</summary>
        public void SetBalance(BalanceDto value) => HandleBalance(value);

        // ------------------------------------------------------------------ the free spins

        // Told of the moment they are given, but never in the middle of a round: what there is to ask waits for the reels.
        private void HandleFreespin(FreespinDto dto)
        {
            if (dto == null || !offerFreeSpins)
                return;

            switch (FreeSpins.Take(dto))
            {
                case SlotFreeSpins.News.Assigned:
                    toOffer = true;
                    if (Auto.Running)
                        SkipForAuto();
                    break;
                case SlotFreeSpins.News.More:
                    Toast(EToastType.Success, FreeSpinsCount());
                    break;
                case SlotFreeSpins.News.Battle:
                    FreeSpins.Playing = !Auto.Running;
                    Toast(EToastType.Success, Translator.T("slot.fs_battle"));
                    break;
                case SlotFreeSpins.News.Gone:
                    // The last one, being played now, or one the server has just refused: the round will say which.
                    if (!freeRound)
                        FreeSpinsGone();
                    break;
            }

            ShowFreeSpins();
        }

        private void OfferFreeSpins()
        {
            toOffer = false;
            if (!FreeSpins.Any)
                return;

            var question = new SlotDialog.Question
            {
                Title = Translator.T("slot.free_spins"),
                Figure = FreeSpins.Left.ToString(CultureInfo.InvariantCulture),
                Yes = Translator.T("slot.play"),
                No = Translator.T("slot.skip"),
                OnYes = () => PlayFreeSpins = true,
                OnNo = () => PlayFreeSpins = false,
                // Not by a stray press: it is the one time the player is told.
                OutsideIsNo = false,
            };

            question.Lines.Add(Translator.T("slot.fs_assigned"));
            question.Lines.Add(Translator.T("bet_info.bet") + ": " + FreeSpins.Text);
            if (FreeSpins.Until.HasValue)
                question.Lines.Add(Translator.Format("slot.fs_until", FreeSpins.Until.Value.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture)));

            offer = question;
            Ask(question);
        }

        // The last one has been played. A dialog rather than a line that goes away by itself: Play bets the balance from here, and
        // a player still pressing it as they were a moment ago would be betting without having meant to.
        private void FreeSpinsOver()
        {
            decimal won = FreeSpins.Won;
            FreeSpins.Finish();
            ShowFreeSpins();

            string code = string.IsNullOrEmpty(currency) ? string.Empty : " " + currency.ToUpperInvariant();
            var question = new SlotDialog.Question
            {
                Title = Translator.T("slot.fs_over"),
                Figure = Bet.Format(won) + code,
                Yes = Translator.T("slot.ok"),
            };
            question.Lines.Add(Translator.T("slot.fs_total"));
            question.OutsideIsNo = false;
            Ask(question);
        }

        // Taken back by the casino, or out of time.
        private void FreeSpinsGone()
        {
            toOffer = false;
            FreeSpins.Finish();
            ShowFreeSpins();

            // Whatever else is being asked stays.
            if (offer != null && dialog.Asked == offer)
                dialog.Close();
            offer = null;

            Toast(EToastType.Warning, Translator.T("slot.fs_gone"));
        }

        private void ShowFreeSpins()
        {
            if (!built)
                return;

            bool playing = FreeSpins.Playing;
            playBlock.Show(playing, Auto.Running, Skin.Classic && inRound && !Auto.Running);
            freeBadge.Show(FreeSpins.Left);
            betBlock.ShowFree(playing ? FreeSpins.Amount.ToString("0.############", CultureInfo.InvariantCulture) : null);
            Refit();

            // The code beside the amount is the spin's own, which is not always the balance's.
            bool own = !playing || string.Equals(FreeSpins.Currency, currency, System.StringComparison.OrdinalIgnoreCase);
            betBlock.ShowCoin(own ? currency : FreeSpins.Currency);
        }

        private string FreeSpinsCount() =>
            Translator.T("slot.free_spins") + ": " + FreeSpins.Left.ToString(CultureInfo.InvariantCulture);

        private void Ask(SlotDialog.Question question)
        {
            MenuOpen = false;
            autoWindow.Close();
            dialog.Open(question);
            dirty = true;
        }

        private static void Toast(EToastType type, string message)
        {
            if (UiManager.Inst == null)
                return;

            UiManager.Inst.OnShowToast.Invoke(new ToastOptions
            {
                Message = message,
                Type = type,
                HideAfter = System.TimeSpan.FromSeconds(4),
            });
        }

        // ------------------------------------------------------------------ the settings

        /// <summary>Puts one of the game's own settings in the bet window, under the levels.</summary>
        public SlotStepper AddStepper(SlotStepper stepper)
        {
            if (stepper == null)
                return null;

            steppers.Add(stepper);
            if (built && (stepper.LessKey != KeyCode.None || stepper.MoreKey != KeyCode.None))
                RebindKeys();

            return stepper;
        }

        public void ClearSteppers()
        {
            steppers.Clear();
            RebindKeys();
        }

        // ------------------------------------------------------------------ the keys

        /// <summary>A key for a button of the game's own: it is pressed as a click presses it, the key is in the hotkeys window,
        /// and the button wears a mark in the page's skin. It waits with the page's own keys while the player is being asked
        /// something, and comes and goes with the page. A key of the page's own given here is the game's from then on.</summary>
        public void AddHotkey(KeyCode key, string label, Button button)
        {
            if (key == KeyCode.None || button == null)
                return;

            ownKeys.RemoveAll(own => own.Key == key);
            ownKeys.Add(new OwnKey { Key = key, Label = label, Button = button });
            RebindKeys();
        }

        public void RemoveHotkey(KeyCode key)
        {
            if (ownKeys.RemoveAll(own => own.Key == key) > 0)
                RebindKeys();
        }

        /// <summary>The mark alone, in the page's skin, for a key the game binds itself.</summary>
        public UiHotkeyMark AddHotkeyMark(Component target, KeyCode key)
        {
            var mark = UiHotkeyMark.On(target, key);
            if (mark == null)
                return null;

            if (!ownMarks.Contains(mark))
                ownMarks.Add(mark);
            PaintMark(mark);
            return mark;
        }

        private void RebindKeys()
        {
            if (!built || !isActiveAndEnabled)
                return;

            DropKeys();
            BindKeys();
        }

        private void BindKey(KeyCode key, string label, Button button)
        {
            if (key == KeyCode.None || button == null)
                return;

            var binding = key == KeyCode.Space && button == playBlock.Button
                ? playSpace = Hotkeys.Bind(key, label, SpaceDown, SpaceUp)
                : Hotkeys.Bind(key, label, button);
            keys.Add(binding);
            MarkButton(button, binding);
        }

        private void MarkButton(Button button, Hotkey binding)
        {
            if (binding == null || !binding.IsBound) return;
            var mark = UiHotkeyMark.On(button);
            if (!marks.Contains(mark))
                marks.Add(mark);
            mark.Follow(binding);
            PaintMark(mark);
        }

        private void PaintMark(UiHotkeyMark mark)
        {
            var face = Skin.HotkeyMark;
            var hit = Skin.HotkeyHit;
            mark.Fill = face.Fill;
            mark.DownFill = hit.Fill;
            mark.TextColor = face.Ink;
            mark.DownTextColor = hit.Ink;
            mark.Border = face.Border;
            mark.DownBorder = hit.Border;
            mark.BorderSize = face.BorderSize;
            mark.CornerRadius = face.Radius;
            mark.Font = Skin.Font;
            mark.transform.SetAsLastSibling();

            if (Skin.Classic)
            {
                mark.Font = SlotClassic.Body;
                mark.DownFill = mark.DownBorder = UiSlotSkin.Accent;
                mark.DownTextColor = SlotClassic.Surface;
            }
            // The stake button spans its whole column. Keep its cap near the caption
            // so it can't be mistaken for a second shortcut on the plus button.
            if (betBlock != null && mark.transform.parent == betBlock.Open.transform)
            {
                float width = ((RectTransform)betBlock.Open.transform).rect.width;
                float inset = Skin.Classic ? Mathf.Max(0f, width * .5f - 47f) : 0f;
                UiWindowParts.Stretch((RectTransform)mark.transform, 0f, Skin.Classic ? -4f : 0f, inset, 0f);
            }
            mark.Hidden = !ShowHotkeyMarks || (!Skin.Classic && Application.isEditor && Phone);
            mark.Refresh();
        }

        private void PaintMarks()
        {
            marks.RemoveAll(mark => mark == null);
            ownMarks.RemoveAll(mark => mark == null);
            foreach (var mark in marks)
                PaintMark(mark);
            foreach (var mark in ownMarks)
                PaintMark(mark);
        }

        // ------------------------------------------------------------------ waking

        void Start()
        {
            // Runtime controllers can mount after the layout has already received OnEnable.
            if (Application.isPlaying && Skin.Classic)
                ApplySpinSpeed();
        }

        void OnEnable()
        {
            EnsureBuilt();
            if (classicMenu == null && Application.isPlaying)
                classicMenu = new SlotClassicMenu(this);
            PlaceOutcomes();

            Bet.OnChanged -= HandleBet;
            Bet.OnChanged += HandleBet;
            navbar.OnPressed.RemoveListener(HandleNavbar);
            navbar.OnPressed.AddListener(HandleNavbar);
            menuOpen = false;
            Translator.OnLocaleChanged += Relabel;

            Listen(true);
            BindKeys();
            Fill();
            Paint();
            dirty = true;
            unswept = true;
        }

        void OnDisable()
        {
            classicMenu?.Close();
            if (navbar != null) navbar.NativeHowToPlay = null;
            Bet.OnChanged -= HandleBet;
            Translator.OnLocaleChanged -= Relabel;

            dialog?.Close();
            autoWindow?.Close();
            betWindow?.Close();
            EndAuto(ESlotAutoStop.Asked);
            restoreBet = false;
            WatchSheet(null);
            Listen(false);
            DropKeys();
            Watch(null);
            tracker.Clear();

            // A layout put away in the middle of a round is not in one when it comes back.
            gameModal = false;
            inRound = false;
            answered = false;
            accepted = false;
            resumed = false;
            freeRound = false;
            toOffer = false;
            FreeSpins.Forget();
            balanceWaiting = false;
            heldBets.Clear();
            heldRounds.Clear();
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            // Deferred: a repaint may make a child, which OnValidate is not allowed to.
            UnityEditor.EditorApplication.delayCall -= ValidateDeferred;
            UnityEditor.EditorApplication.delayCall += ValidateDeferred;
        }

        private void ValidateDeferred()
        {
            if (this != null && isActiveAndEnabled)
                Paint();
        }
#endif

        public void EnsureBuilt()
        {
            if (built && betBlock != null && betWindow != null && stage != null && playZone != null && history != null && navbar != null)
                return;

            Rebuild();
        }

        /// <summary>Makes whatever part is missing and arranges the page. Safe to call as often as you like.</summary>
        [ContextMenu("Rebuild")]
        public void Rebuild()
        {
            var self = (RectTransform)transform;

            background = UiWindowParts.Rect(self, "Background");
            stage = UiWindowParts.Rect(self, "Stage");
            topBar = UiWindowParts.Box(self, "Top Bar");
            bottomBar = UiWindowParts.Box(self, "Bottom Bar");
            outcomes = UiWindowParts.Rect(self, "Outcomes");
            balanceZone = UiWindowParts.Rect(self, "Balance");
            betZone = UiWindowParts.Rect(self, "Bet");
            group = UiWindowParts.Box(self, "Group");
            group.raycastTarget = true;

            // Under what is in it, also in a page saved before there was one.
            group.transform.SetSiblingIndex(bottomBar.transform.GetSiblingIndex() + 1);
            winZone = UiWindowParts.Rect(self, "Win");
            freeZone = UiWindowParts.Rect(self, "Free");
            autoZone = UiWindowParts.Rect(self, "Auto");
            playZone = UiWindowParts.Rect(self, "Play");
            divider = UiWindowParts.Box(self, "Divider");
            divider.raycastTarget = false;
            menuZone = UiWindowParts.Rect(self, "Menu");
            menuButton = UiSlotParts.Button(Content(menuZone), "Button");
            UiSlotParts.On(menuButton, () => MenuOpen = !MenuOpen);

            // Behind the open menu and over everything else, so that a press anywhere but on it closes it.
            menuShade = UiWindowParts.Rect(self, "Menu Shade");
            var shade = UiSlotParts.Need<Image>(menuShade.gameObject);
            shade.color = Color.clear;
            var shut = UiSlotParts.Need<Button>(menuShade.gameObject);
            shut.transition = Selectable.Transition.None;
            shut.navigation = new Navigation { mode = Navigation.Mode.None };
            UiSlotParts.On(shut, () => MenuOpen = false);
            UiCursorHint.Set(menuShade.gameObject, ECursor.Default);

            navZone = UiWindowParts.Rect(self, "Navigation");
            menuRing = null;

            topBar.raycastTarget = true;
            bottomBar.raycastTarget = true;

            betBlock = new SlotBetBlock();
            betBlock.Build(Content(betZone), Bet, PressBet);
            winBlock = new SlotWinBlock();
            winBlock.Build(Content(winZone));
            freeBadge = new SlotFreeBadge();
            freeBadge.Build(Content(freeZone), PressFree);
            autoBlock = new SlotAutoBlock();
            autoBlock.Build(Content(autoZone), PressAuto);
            playBlock = new SlotPlayBlock();
            playBlock.Build(Content(playZone), Press);
            balanceBlock = new SlotBalanceBlock();
            balanceBlock.Build(Content(balanceZone));
            Auto.Options = autoOptions;
            autoWindow = new SlotAutoWindow();
            autoWindow.Build(self, Auto, () => StartAuto());
            autoWindow.Stake = () => Bet.Total;
            autoWindow.Format = value => SlotClassic.Figure(Bet.Format(value));
            betWindow = new SlotBetWindow();
            betWindow.Build(self, Bet, steppers, AskAllIn);
            dialog = new SlotDialog();
            dialog.Build(self);

            // Over the page, in this order: what a press beside the open menu lands on, the menu and its button, and the windows.
            foreach (var over in new[] { playZone, freeZone, menuShade, menuZone, navZone, autoWindow.Root, betWindow.Root, dialog.Root })
                over.SetAsLastSibling();

            history = UiWindowParts.Find<UiHistory>(outcomes, "History");
            bool made = history == null;
            if (made)
            {
                // Switched off while it is made: it wakes as it is added otherwise, and says it has nothing to draw a bet with
                // a line before it is given something.
                var holder = UiWindowParts.Rect(outcomes, "History");
                holder.gameObject.SetActive(false);
                history = holder.gameObject.AddComponent<UiHistory>();
                history.Preview = false;
            }

            // The layout feeds it, so an outcome can wait for the reels.
            history.FollowState = false;
            if (history.ElementPrefab == null)
                history.ElementPrefab = UiSlotChip.Template(self);
            if (made)
                history.gameObject.SetActive(true);
            PlaceOutcomes();

            navbar = UiWindowParts.Find<UiNavbar>(navZone, "Navbar");
            if (navbar == null)
                navbar = UiNavbar.Create(navZone, "Navbar", ENavbarFlow.Vertical);

            if (classicMenu == null && Application.isPlaying)
                classicMenu = new SlotClassicMenu(this);
            built = true;
            dirty = true;

            Paint();
        }

        // A part the page has twice: made in a scene by a newer version of this before its prefab had the part, and then brought
        // by the prefab as well. Nothing places the second, so it lies over whatever is where it was made. True if there was one.
        private bool Sweep()
        {
            bool any = Sweep(transform, true);
            foreach (var zone in new[] { betZone, winZone, freeZone, autoZone, playZone, balanceZone, menuZone })
                any |= Sweep(Content(zone), false);

            return any;
        }

        private static readonly HashSet<string> Parts = new HashSet<string>
        {
            "Background", "Stage", "Top Bar", "Bottom Bar", "Outcomes", "Balance", "Bet", "Win", "Free", "Auto", "Play",
            "Divider", "Group", "Menu", "Menu Shade", "Navigation", "Question", "Auto Panel", "Bet Panel", "Chip",
        };

        // The first is kept, which is the one everything is found by. Under the layout itself only the page's own names are
        // looked at: a game may have put things of its own there.
        private static bool Sweep(Transform parent, bool known)
        {
            var seen = new HashSet<string>();
            var doubles = new List<GameObject>();
            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if ((!known || Parts.Contains(child.name)) && !seen.Add(child.name))
                    doubles.Add(child.gameObject);
            }

            foreach (var extra in doubles)
            {
                // Off as well: in play mode it is not gone until the end of the frame.
                extra.SetActive(false);
                UiWindowParts.Discard(extra);
            }

            return doubles.Count > 0;
        }

        // What a block is drawn in: its zone at the block's own size, drawn up with the page.
        private static RectTransform Content(RectTransform zone) => UiWindowParts.Rect(zone, "Content");

        // The newest at the left, and each comes in from there as the rest move along to let it. Put on again as the page wakes:
        // the strip and the chip are saved with the page, as they were when it was made.
        private void PlaceOutcomes()
        {
            if (history.ElementPrefab is UiSlotChip && history.ElementPrefab.transform.parent == transform)
                UiSlotChip.Template(transform);

            var style = history.Style;
            style.Gap = ChipGap;
            style.SlideIn = true;
            style.AppearDuration = ChipSeconds;
            style.AppearScale = 1f;
            style.AppearFade = false;

            history.Order = EHistoryOrder.NewestFirst;
            history.Align = EHistoryAlign.Start;
            history.Overflow = EHistoryOverflow.Clamp;
            history.ApplyStyle();
        }

        // ------------------------------------------------------------------ arranging

        void Update()
        {
            if (!built || !Application.isPlaying)
                return;

            if (toOffer && !inRound && !Asking)
                OfferFreeSpins();

            // Before the question over it answers to the same key.
            betWindow.Update(dialog.IsOpen);
            dialog.Update();
            autoWindow.Update();

            if (Auto.Running)
                RunAuto();
            classicMenu?.Update();

            if (MenuOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                MenuOpen = false;

            // Tab down the menu's rows, and Enter on the one the ring is round.
            if (MenuOpen)
            {
                if (menuRing == null)
                    menuRing = new SlotKeyRing(navZone, -3f);
                menuRing.Update(MenuRows);
            }

            SyncKeys();
        }

        private void SyncKeys()
        {
            bool allowKeys = !Asking;
            foreach (var key in keys)
            {
                if (key != null)
                    key.Enabled = allowKeys;
            }
        }

        void LateUpdate()
        {
            if (!built)
                return;

            if (unswept)
            {
                unswept = false;
                if (Sweep())
                {
                    // What the page had hold of may be the one that has gone.
                    Rebuild();
                    navbar.OnPressed.RemoveListener(HandleNavbar);
                    navbar.OnPressed.AddListener(HandleNavbar);
                    DropKeys();
                    BindKeys();
                    ShowFreeSpins();
                }
            }

            // A StateManager that woke after this did, or that is in a scene loaded later.
            if (Application.isPlaying)
                WatchSheet(history.BetInfoSheet);

            if (followState && heard == null)
            {
                Listen(true);
                if (heard != null)
                    Fill();
            }

            // Process releases from the EventSystem and the hotkey driver before deciding
            // whether to request another round. Never re-enter OnPlay inside EndRound.
            if (waitForSpaceRelease && !(Hotkeys.Reader ?? HotkeyInput.Read)(KeyCode.Space))
                waitForSpaceRelease = false;
            if (playPointer.HasValue || spaceHeld)
            {
                UpdatePlayHold();
                if (boostHeld && heldRound == HeldRound.Settled && settledFrame != Time.frameCount)
                    RepeatHeldPlay();
            }

            Arrange();
            Enable();

            // Only the displayed digits change while counting up.
            if (winStart >= 0f)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - winStart) / .42f);
                decimal amount = t >= 1f ? shownWin : winFrom + (shownWin - winFrom) * (decimal)t;
                winBlock.Count(SlotClassic.Figure(Bet.Format(amount)));
                if (t >= 1f)
                    winStart = -1f;
            }
        }

        private void Arrange()
        {
            if (canvas == null)
                canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
                return;

            var root = canvas.rootCanvas;
            var size = ((RectTransform)transform).rect.size;
            if (size.x <= 1f || size.y <= 1f)
                return;

            // Page pixels per canvas unit.
            float pixels = Mathf.Max(0.01f, root.scaleFactor / UiWindowScreen.PixelRatio);
            var measure = new Vector3(size.x, size.y, pixels);
            float length = Mathf.Max(navbar.Rect.sizeDelta.x, navbar.Rect.sizeDelta.y);

            if (!dirty && measure == measured && Mathf.Approximately(length, navLength))
                return;

            bool first = measured == Vector3.zero;
            measured = measure;
            navLength = length;
            dirty = false;

            var before = Shape;
            Shape = Choose(size * pixels);

            tracker.Clear();

            // What makes a unit a page pixel, so a control drawn 44 high is 44 on a phone. On a screen bigger than the page was
            // drawn for everything grows with it. Worked out from the page and not from the canvas, so that a game whose canvas
            // is scaled another way, or not at all, comes out the same size as every other.
            var page = size * pixels;
            float grown = Mathf.Max(1f, Mathf.Min(page.x / PageWidth, page.y / PageHeight));
            float wanted = grown / pixels;
            float top = Mathf.Min(wanted, size.y * TopShare / TopHeight);
            float topHeight = TopHeight * top;

            Zone(background, 0f, 0f, size.x, size.y);
            Zone(dialog.Root, 0f, 0f, size.x, size.y);
            Zone(autoWindow.Root, 0f, 0f, size.x, size.y);
            Zone(betWindow.Root, 0f, 0f, size.x, size.y);
            Zone(menuShade, 0f, 0f, size.x, size.y);

            Zone(topBar.rectTransform, 0f, 0f, size.x, topHeight);
            Zone(outcomes, 0f, 0f, size.x, topHeight);
            Strip(topHeight, size.x, top);

            // In the editor a page drawn for a phone is a phone's page: there is no finger there to ask about.
            navbar.WithoutHotkeys = Application.isEditor && Phone;

            if (Skin.Classic)
                Classic(size, wanted, pixels);
            else if (Shape == ESlotShape.Stack)
                Stack(size, wanted, topHeight);
            else
                Row(size, wanted, topHeight);

            ShowMenu();
            PaintMarks();
            Sharpen();

            if (first || before != Shape)
                OnShapeChanged.Invoke(Shape);
        }

        // TextMeshPro works out how sharp a letter's edge is from the label's scale against the canvas's, and works it out again
        // only when the scale on screen changes. Here the two change against each other and the one on screen stays the same -
        // a phone turned on its side - which left every label smeared until something else rewrote it.
        private void Sharpen()
        {
            GetComponentsInChildren(true, labels);
            foreach (var label in labels)
                label.SetAllDirty();
            labels.Clear();
        }

        private ESlotShape Choose(Vector2 page)
        {
            // In a narrow, nearly square view the single row leaves too little
            // space for a high-precision stake between its two buttons.
            if (Skin.Classic && page.x < 520f && page.x < page.y * 1.4f)
                return ESlotShape.Stack;

            if (page.x < page.y)
                return page.x >= WideUpright ? ESlotShape.Row : ESlotShape.Stack;

            return page.y < ShortScreen ? ESlotShape.Side : ESlotShape.Row;
        }

        // The viewport places the keys, so changing a value never shifts one of them or a popover anchor.
        // Amounts too long for their room are all written smaller. They are never condensed.
        private void Classic(Vector2 size, float wanted, float pixels)
        {
            bool stack = Shape == ESlotShape.Stack;
            // Same responsive type scale as the preview, in page pixels rather than physical pixels.
            float em = stack ? Mathf.Clamp(size.x * pixels * .038f, 12f, 17f)
                : Mathf.Clamp(Mathf.Min(size.x * .0212f, size.y * .024f) * pixels, 13.5f, 19f);
            float height = stack ? 132f : 96f;
            float scale = Mathf.Min(em / ((stack ? 15f : 17f) * pixels), Mathf.Min(size.x / (stack ? 320f : 560f),
                size.y * (stack ? 0.30f : 0.20f) / height));
            // An upright phone keeps the outer amounts well clear of the screen's edges.
            float available = size.x / scale - (stack ? 44f : 16f);
            float y = size.y - height * scale;
            float left, figure;
            spans = Spans;
            if (stack)
            {
                float width = Mathf.Min(available, 500f);
                left = (size.x - width * scale) * .5f;
                float line = y + 10f * scale;
                float keys = line + 56f * scale;
                // The stake stays over Play with what it needs, and the outer two get the rest. At least
                // 10 is left between two amounts.
                float bet = Mathf.Max(spans.y, 80f / SlotClassic.PhoneFigure);
                figure = Mathf.Min(SlotClassic.PhoneFigure, (width * .5f - 10f) / (bet * .5f + Mathf.Max(spans.x, spans.z)));
                float middle = bet * figure + 4f;
                float outer = (width - middle) * .5f - 6f;
                betBlock.Middle = middle;
                Zone(balanceZone, left, line, outer * scale, 42f * scale);
                Zone(winZone, left + (width - outer) * scale, line, outer * scale, 42f * scale);
                Zone(betZone, left, line, width * scale, 112f * scale);
                Zone(menuZone, left + (width * .10f - 22f) * scale, keys, 44f * scale, 44f * scale);
                Zone(autoZone, left + (width * .90f - 22f) * scale, keys - 3f * scale, 44f * scale, 50f * scale);
                Zone(playZone, (size.x - 64f * scale) * .5f, keys - 10f * scale, 64f * scale, 64f * scale);
            }
            else
            {
                // Each column holds an amount with eight decimals at full size, and little more, to keep the bar short.
                const float menu = 44f, steps = 88f, play = 76f;
                const float balanceWidth = 140f, winWidth = 122f, betWidth = 118f;
                const float columns = balanceWidth + winWidth + betWidth;
                float auto = allowAuto ? 56f : 0f;
                float fixedWidth = menu + 6f + 16f + 14f + steps + 6f + auto + play;
                float width = Mathf.Min(available, fixedWidth + columns);
                float fit = (width - fixedWidth) / columns;
                figure = Mathf.Min(SlotClassic.WideFigure, Mathf.Min((balanceWidth * fit - 2f) / spans.x,
                    Mathf.Min((winWidth * fit - 2f) / spans.z, (betWidth * fit - 2f) / spans.y)));
                left = (size.x - width * scale) * .5f;
                float row = y + 15f * scale;
                float x = left;
                void Next(RectTransform zone, float wide, float gap)
                {
                    Zone(zone, x, row, wide * scale, 54f * scale);
                    x += (wide + gap) * scale;
                }
                Next(menuZone, menu, 6f);
                Next(balanceZone, balanceWidth * fit, 16f);
                Next(winZone, winWidth * fit, 14f);
                Next(betZone, steps + betWidth * fit, 6f);
                Zone(autoZone, x, row, 50f * scale, 54f * scale);
                Zone(playZone, x + auto * scale, y + 4f * scale, play * scale, play * scale);
            }

            Zone(stage, 0f, 0f, size.x, y);
            Zone(bottomBar.rectTransform, 0f, size.y - height * 1.48f * scale, size.x, height * 1.48f * scale);
            balanceBlock.Stacked = winBlock.Stacked = stack;
            balanceBlock.Figure = winBlock.Figure = betBlock.Figure = figure;
            Blocks(scale);
            float center = menuZone.anchoredPosition.x + menuZone.sizeDelta.x * .5f;
            float unit = 1f / pixels;
            float top = y - 14f * unit;
            if (classicMenu != null)
            {
                // Older scenes can serialize a zero scale on the inactive Navigation zone.
                // Only the panel inside it should scale to fit the available height.
                Scale(navZone, 1f);
                classicMenu.Place(navZone, center, size, top, unit);
            }
            else
                Menu(Mathf.Min(wanted, 1.2f / pixels), left, top, 0f);
            betWindow.Popover.Anchor(betBlock.Open, top, unit);
            autoWindow.Popover.Anchor(autoBlock.Button, top, unit);
        }

        private void Row(Vector2 size, float wanted, float top)
        {
            const float inner = RowWide;
            const float bet = RowBet;
            float s = Mathf.Min(wanted, (size.x - Margin * 2f) / inner);
            s = Mathf.Min(s, size.y * RowShare / (RowBar + RowBottom));

            float left = (size.x - inner * s) * 0.5f;
            float bar = RowBar * s;
            float y = size.y - bar - RowBottom * s;
            float line = y + (RowBar - RowControl) * 0.5f * s;
            Zone(bottomBar.rectTransform, left, y, inner * s, bar);

            // From the left: the menu, and the balance.
            float x = left + RowPad * s;
            Zone(menuZone, x, y + (RowBar - MenuButton) * 0.5f * s, MenuButton * s, MenuButton * s);
            x += (MenuButton + BlockGap) * s;
            Zone(divider.rectTransform, x, y + 12f * s, Mathf.Max(1f, s), (RowBar - 24f) * s);
            x += (BlockGap + 8f) * s;
            Zone(balanceZone, x, line, RowBalance * s, RowControl * s);
            float from = x + (RowBalance + BlockGap) * s;

            // From the right, in the group: Auto, Play and the bet.
            float auto = allowAuto ? RowAuto + 4f : 0f;
            float grouped = bet + RowPlay + BlockGap * 2f + auto;
            float right = left + (inner - RowPad) * s;
            Zone(group.rectTransform, right - grouped * s, line, grouped * s, RowControl * s);
            x = right;
            Zone(autoZone, x - (RowAuto + 2f) * s, y + (RowBar - RowAuto) * 0.5f * s, RowAuto * s, RowAuto * s);
            x -= (auto + BlockGap) * s;
            Zone(playZone, x - RowPlay * s, y + (RowBar - RowPlay) * 0.5f * s, RowPlay * s, RowPlay * s);
            x -= (RowPlay + BlockGap) * s;
            Zone(betZone, x - bet * s, line, bet * s, RowControl * s);
            x = right - (grouped + BlockGap) * s;

            // And what is left between them.
            Zone(winZone, from, y, Mathf.Max(0f, x - from), bar);

            Blocks(s);
            Menu(wanted, left, y, top);
            Zone(stage, 0f, top, size.x, y - top);
        }

        private void Stack(Vector2 size, float wanted, float top)
        {
            const float height = Margin * 2f + StackWin + StackPlay + StackLine + BlockGap * 2f;
            float s = Mathf.Min(wanted, size.y * StackShare / height);

            // Across the whole screen, as far as a thumb reaches: on a wide upright screen it stays in its middle.
            float inner = Mathf.Min(size.x / s - Margin * 2f, StackMost);
            float left = (size.x - inner * s) * 0.5f;
            float bar = height * s;
            float y = size.y - bar;
            Zone(bottomBar.rectTransform, 0f, y, size.x, bar);

            y += Margin * s;
            Zone(winZone, left, y, inner * s, StackWin * s);

            y += (StackWin + BlockGap) * s;
            float middle = left + inner * 0.5f * s;
            float side = (inner - StackPlay) * 0.25f * s;
            float half = StackSide * 0.5f * s;
            float at = y + (StackPlay - StackSide) * 0.5f * s;
            Zone(playZone, middle - StackPlay * 0.5f * s, y, StackPlay * s, StackPlay * s);
            Zone(menuZone, left + side - half, at, StackSide * s, StackSide * s);
            Zone(autoZone, left + inner * s - side - half, at, StackSide * s, StackSide * s);
            Zone(divider.rectTransform, 0f, 0f, 0f, 0f);

            y += (StackPlay + BlockGap) * s;
            Zone(balanceZone, left, y, (inner - StackBet - BlockGap) * s, StackLine * s);
            Zone(betZone, left + (inner - StackBet) * s, y, StackBet * s, StackLine * s);
            Zone(group.rectTransform, left + (inner - StackBet) * s, y, StackBet * s, StackLine * s);

            Blocks(s);
            Menu(wanted, 0f, size.y - bar, top);
            Zone(stage, 0f, top, size.x, size.y - top - bar);
        }

        private void Blocks(float s)
        {
            // On the edge of Play, half way between its left and its top.
            var play = playZone.anchoredPosition;
            float round = playZone.sizeDelta.x;
            float badge = BadgeSize * s;
            float edge = round * 0.1464f;
            Zone(freeZone, play.x + edge - badge * 0.5f, -play.y + edge - badge * 0.5f, badge, badge);

            var size = Cover(menuZone, s);
            UiSlotParts.Place(menuButton, 0f, 0f, size.x, size.y);
            size = Cover(balanceZone, s);
            balanceBlock.Place(size.x, size.y);
            size = Cover(winZone, s);
            winBlock.Place(size.x, size.y);
            size = Cover(freeZone, s);
            freeBadge.Place(size.x, size.y);
            UiWindowScreen.GrowTapArea(freeBadge.Button.targetGraphic, 40f);
            size = Cover(betZone, s);
            betBlock.Place(size.x, size.y);
            size = Cover(playZone, s);
            playBlock.Place(size.x, size.y);
            size = Cover(autoZone, s);
            autoBlock.Place(size.x, size.y);
        }

        // The menu, standing on the bar. It takes no room: it is over the game, and only while it is open.
        private void Menu(float wanted, float left, float bottom, float top)
        {
            float room = bottom - top;
            float n = Mathf.Min(wanted, room / Mathf.Max(1f, navLength));
            Zone(navZone, left, top, (NavWide + NavPadding * 2f) * n, room);
            Dock(ERectAnchor.BottomLeft, n, Vector2.zero);
        }

        // The menu as it is now: whether it is on screen, and its button, which is what closes it while it is.
        private void ShowMenu()
        {
            if (!built)
                return;

            Show(menuShade, menuOpen);
            bool opening = menuOpen && !navZone.gameObject.activeSelf;
            Show(navZone, menuOpen);
            if (classicMenu != null)
                classicMenu.Show(menuOpen, Skin.Classic);
            if (opening && Application.isPlaying)
                SlotClassic.Menu(navZone, Skin.Classic);

            // Only its lines, on the bar it is in.
            var face = UiSlotParts.Bare(Skin.BottomBar.Ink, 12f);
            UiSlotParts.Dress(menuButton, face, Skin);
            float span = ((RectTransform)menuButton.transform).sizeDelta.x;
            if (Skin.Classic)
            {
                SlotClassicIcon.Draw(menuButton, SlotClassicIcon.Kind.Menu,
                    span * .625f, menuOpen ? UiSlotSkin.Accent : face.Ink);
                return;
            }
            SlotClassicIcon.Hide(menuButton);
            UiSlotParts.Glyph(menuButton.transform, menuOpen ? ESlotGlyph.Cross : ESlotGlyph.Menu, span * 0.42f, face.Ink, menuOpen ? Skin.Close : Skin.Menu);
        }

        private void MenuRows(List<Selectable> into)
        {
            if (navbar != null)
                into.AddRange(navZone.GetComponentsInChildren<Button>());
        }

        private static void Show(RectTransform rect, bool on)
        {
            if (rect.gameObject.activeSelf != on)
                rect.gameObject.SetActive(on);
        }

        private void Dock(ERectAnchor to, float scale, Vector2 offset)
        {
            // Down, always: a column beside the game, or a menu.
            const ENavbarFlow flow = ENavbarFlow.Vertical;
            if (navbar.Flow != flow)
                navbar.Flow = flow;
            if (!navbar.FitToButtons)
                navbar.FitToButtons = true;
            if (!navbar.Docked)
                navbar.Docked = true;
            if (navbar.DockTo != to)
                navbar.DockTo = to;

            if (navbar.DockOffset != offset)
                navbar.DockOffset = offset;

            Scale(navbar.Rect, scale);
        }

        // The outcomes strip, drawn up by its scale while it still covers its zone. A chip is the game's own, whatever size it
        // was drawn at: one too tall for the bar is drawn down into it, so the outcomes are the same height in every game.
        private void Strip(float height, float width, float scale)
        {
            float inset = ChipInset * scale;
            float chip = history.ElementPrefab != null ? history.ElementPrefab.Rect.rect.height : 0f;
            if (chip > ChipHeight)
                scale *= ChipHeight / chip;

            var rect = history.Rect;
            tracker.Add(this, rect, DrivenTransformProperties.All);
            UiSlotParts.Place(rect, inset, 0f, (width - inset) / scale, height / scale);
            Scale(rect, scale);
        }

        private void Zone(RectTransform rect, float x, float y, float width, float height)
        {
            // Driven, so the inspector greys it out and says by what: a page a game moved one button of is not the same page.
            tracker.Add(this, rect, DrivenTransformProperties.All);
            UiSlotParts.Place(rect, x, y, width, height);
            Scale(rect, 1f);
        }

        private Vector2 Cover(RectTransform zone, float s)
        {
            var content = Content(zone);
            tracker.Add(this, content, DrivenTransformProperties.All);

            var size = zone.sizeDelta / s;
            UiSlotParts.Place(content, 0f, 0f, size.x, size.y);
            Scale(content, s);
            return size;
        }

        private static void Scale(RectTransform rect, float s)
        {
            var scale = new Vector3(s, s, 1f);
            if (rect.localScale != scale)
                rect.localScale = scale;
            if (rect.localRotation != Quaternion.identity)
                rect.localRotation = Quaternion.identity;
        }

        // ------------------------------------------------------------------ painting

        /// <summary>Puts the skin on every part.</summary>
        public void Paint()
        {
            if (!built)
                return;

            var dressed = Skin;
            if (isActiveAndEnabled)
                Watch(dressed);

            UiSlotParts.Dress(topBar, dressed.TopBar);
            UiSlotParts.Dress(bottomBar, dressed.BottomBar);
            UiSlotParts.Dress(group, dressed.Panel);
            Show(topBar.rectTransform, !dressed.Classic);
            Show(outcomes, !dressed.Classic);
            Show(group.rectTransform, !dressed.Classic);
            Show(divider.rectTransform, !dressed.Classic);
            bottomBar.raycastTarget = !dressed.Classic;
            if (dressed.Classic)
                SlotClassic.Fade(bottomBar);
            else if (navZone.Find("Popover Tip") is Transform tip)
                tip.gameObject.SetActive(false);
            autoWindow.Popover.Enabled = betWindow.Popover.Enabled = dressed.Classic;
            dialog.Classic = dressed.Classic;
            navbar.BeforeOpen = dressed.Classic ? SlotClassic.Center : null;
            ConfigureGuide();

            betBlock.Paint(dressed);
            winBlock.Paint(dressed);
            ShowWin(shownWin);
            freeBadge.Paint(dressed);
            autoBlock.Paint(dressed);
            playBlock.Paint(dressed);
            if (Application.isPlaying && dressed.Classic)
                playBlock.Button.GetComponent<SlotClassicButton>().PlayOwner = this;
            balanceBlock.Paint(dressed);

            var line = dressed.BottomBar.Ink;
            line.a = 0.16f;
            UiSlotParts.Pill(divider, line, 0f);

            foreach (var element in history.Elements)
            {
                if (element is UiSlotChip chip)
                    chip.Paint();
            }

            PaintNavbar(dressed);
            ShowMenu();
            PaintMarks();

            ShowBalance();
            dirty = true;
        }

        private void PaintNavbar(UiSlotSkin dressed)
        {
            foreach (var slot in navbar.Buttons)
            {
                // Custom is the game's own button, with a picture of its own.
                if (slot != null && slot.Kind != ENavbarButton.Custom)
                    slot.Icon = dressed.NavIcon(slot.Kind);
            }

            var style = navbar.Style.Clone();
            style.ShowBar = true;

            // Solid: it is over the game, and what would show through it is the reels.
            var fill = dressed.NavBar.Fill;
            fill.a = 1f;
            style.BarFill = fill;
            style.BarCornerRadius = dressed.Classic ? 18f : 0f;
            style.BarPadding = NavPadding;
            style.ButtonSize = new Vector2(NavWide, NavRow);
            style.ButtonSpacing = NavSpacing;
            style.ButtonCornerRadius = dressed.Classic ? 12f : 0f;
            // A list rather than a row of buttons: each is the menu's own colour until its window is open.
            style.ButtonFill = fill;
            style.ButtonActiveFill = dressed.NavActive;
            style.IconColor = dressed.NavIcons.Count > 0 ? Color.white : dressed.NavBar.Ink;
            style.IconScale = 0.46f;
            style.IconThickness = 3f;
            style.ShowLabels = true;
            style.LabelsBeside = true;
            style.LabelSize = 15f;
            style.LabelGap = 2f;
            style.LabelColor = dressed.NavBar.Ink;
            style.LabelFont = dressed.Classic ? SlotClassic.Body : dressed.Font ?? TMP_Settings.defaultFontAsset;
            style.Waves = dressed.Waves;
            style.WaveSpread = 8f;
            navbar.Style = style;
            SlotClassicShadow.Set(navbar.GetComponent<RoundedBox>(), dressed.Classic);
        }

        // A skin edited in the inspector repaints every page wearing it.
        private void Watch(UiSlotSkin wearing)
        {
            if (watched == wearing)
                return;

            if (watched != null)
                watched.OnChanged -= PaintLater;

            watched = wearing;

            if (watched != null)
                watched.OnChanged += PaintLater;
        }

        private void PaintLater()
        {
            if (Application.isPlaying && Skin.Classic)
            {
                Paint();
                return;
            }
#if UNITY_EDITOR
            // Raised from the skin's OnValidate, where nothing may be made.
            UnityEditor.EditorApplication.delayCall -= PaintWatched;
            UnityEditor.EditorApplication.delayCall += PaintWatched;
#else
            Paint();
#endif
        }

#if UNITY_EDITOR
        private void PaintWatched()
        {
            if (this != null && isActiveAndEnabled)
                Paint();
        }
#endif

        private void Relabel()
        {
            betBlock?.Relabel();
            winBlock?.Relabel();
            autoBlock?.Relabel();
            balanceBlock?.Relabel();
            autoWindow?.Relabel();
            betWindow?.Relabel();
            ShowFreeSpins();
            dirty = true;
        }

        private void Enable()
        {
            bool auto = Auto.Running;
            bool open = (!inRound && !auto && !gameModal && !readingGuide) || !Application.isPlaying;
            bool free = FreeSpins.Playing;

            if (Application.isPlaying)
                menuButton.interactable = !gameModal && !readingGuide;
            // What a free spin is played at is not the player's to change.
            betBlock.Enable(open && !free);
            bool busy = Skin.Classic && inRound && !auto;
            UiSlotParts.Enable(playBlock.Button, auto || (open && Playable && (Bet.Ready || free)), Skin, busy);
            UiSlotParts.Enable(freeBadge.Button, open, Skin);
            UiSlotParts.Enable(autoBlock.Button, auto || (open && Playable && Bet.Ready), Skin);
            playBlock.Show(free, auto, busy);
            autoBlock.Show(auto, auto && Skin.Classic ? Auto.Left : -1);
            Show(autoZone, allowAuto);

            // Classic keeps the active icon centered. A custom skin retains its own countdown.
            string caption = playCaption;
            if (auto)
                caption = !Skin.Classic && Auto.Left >= 0 ? Auto.Left.ToString(CultureInfo.InvariantCulture) : string.Empty;
            else if (busy)
                caption = string.Empty;
            if (caption == null)
                caption = !free && Bet.Ready && Bet.Count > 1 ? Bet.Count.ToString(CultureInfo.InvariantCulture) + " × " + Bet.Text : string.Empty;

            if (caption != shownCaption)
            {
                shownCaption = caption;
                playBlock.Say(caption);
            }
        }

        // ------------------------------------------------------------------ pressing

        // Max is everything the player may put on one bet, so it is asked for rather than taken. Yes sets the stake; nothing is
        // bet until Play is pressed. Already there, there is nothing to ask.
        private void AskAllIn()
        {
            decimal most = Bet.HighestFor(balance);
            if (inRound || most <= 0m || most == Bet.Amount)
                return;

            string code = string.IsNullOrEmpty(currency) ? string.Empty : " " + currency.ToUpperInvariant();
            Ask(new SlotDialog.Question
            {
                Title = Translator.T("slot.all_in"),
                Figure = Bet.Format(most * Bet.Count) + code,
                Yes = Translator.T("slot.yes"),
                No = Translator.T("slot.no"),
                OnYes = () => Bet.ToHighest(balance),
            });
        }

        private bool ImmediatePlay => PlayOnPointerDown && Skin.Classic;
        private bool PressedPlay => ImmediatePlay && playPointer.HasValue && !pointerStopsAuto;

        // The triangle is deliberately non-interactable. Consume this press even if SkipSpin
        // settles the round synchronously. Its release has no matching hold and cannot play.
        internal bool TrySkipSpin()
        {
            if (!ImmediatePlay || !inRound || Auto.Running) return false;
            if (isActiveAndEnabled && !Asking && !MenuOpen && !playPointer.HasValue && !spaceHeld)
                gameObject.SendMessage("SkipSpin", SendMessageOptions.DontRequireReceiver);
            return true;
        }

        private bool AcceptPlayDown()
        {
            if (!ImmediatePlay) return true;
            if (!isActiveAndEnabled || Asking || MenuOpen) return false;
            if (!Auto.Running && (!Playable || toOffer || (!FreeSpins.Playing &&
                (!Bet.Ready || Bet.Total <= 0m || KnownBalance < Bet.Total)))) return false;

            // A second tap can start in the same frame as the previous up/click pair.
            consumedClickFrame = -1;
            return true;
        }

        internal void BeginPlayPointer(int id)
        {
            if (!isActiveAndEnabled || playPointer.HasValue || spaceHeld || Asking || MenuOpen || (inRound && !Auto.Running))
                return;
            if (!AcceptPlayDown()) return;
            playPointer = id;
            pointerStopsAuto = Auto.Running;
            BeginPlayHold();
            if (PressedPlay) playBlock.Button.onClick.Invoke();
        }

        private void BeginPlayHold()
        {
            boostAt = Time.unscaledTimeAsDouble + HoldSeconds;
            heldStake = Bet.Total;
            heldFree = FreeSpins.Playing;
            heldGrant = heldFree ? FreeSpins.Id : null;
        }

        internal void ExitPlayPointer(int id)
        {
            if (playPointer == id) CancelPlayHold();
        }

        internal void EndPlayPointer(int id)
        {
            // The input module decides to send a click before it dispatches pointer-up.
            // Holds, immediate presses and skips have already acted, even after settlement.
            if (playPointer != id)
            {
                consumedClickFrame = Time.frameCount;
                return;
            }
            UpdatePlayHold();
            if (boostHeld || PressedPlay || !playPointer.HasValue)
                consumedClickFrame = Time.frameCount;
            CancelPlayHold();
        }

        private void SpaceDown()
        {
            var button = playBlock.Button;
            if (waitForSpaceRelease || playPointer.HasValue || !button.isActiveAndEnabled) return;
            if (TrySkipSpin() || !button.IsInteractable() || !AcceptPlayDown()) return;
            if (Skin.Classic && !Auto.Running && !Asking && !MenuOpen && !inRound && Playable)
            {
                spaceHeld = true;
                BeginPlayHold();
            }
            // Space plays immediately. A repeat must wait for both the threshold and settlement.
            button.onClick.Invoke();
        }

        private void SpaceUp()
        {
            if (!spaceHeld) return;
            // Key-up can be polled before Update on the frame that crosses the threshold.
            UpdatePlayHold();
            CancelPlayHold();
        }

        private void UpdatePlayHold()
        {
            if (!Skin.Classic || Asking || MenuOpen || Auto.Running != pointerStopsAuto ||
                (!pointerStopsAuto && (toOffer || heldFree != FreeSpins.Playing ||
                    (heldFree ? heldGrant != FreeSpins.Id : heldStake != Bet.Total))) ||
                (spaceHeld && (playSpace == null || !playSpace.IsBound || !playSpace.Enabled || !Hotkeys.Enabled)) ||
                (playPointer.HasValue && !PressedPlay && !boostHeld && !pointerStopsAuto &&
                    (inRound || !Playable || !playBlock.Button.IsInteractable())))
            {
                CancelPlayHold();
                return;
            }
            if (pointerStopsAuto || boostHeld || Time.unscaledTimeAsDouble < boostAt) return;

            boostHeld = true;
            if (classicMenu.SpinSpeed != 2) ApplySpinSpeed();
            if (playPointer.HasValue && !PressedPlay) playBlock.Button.onClick.Invoke();
        }

        private void RepeatHeldPlay()
        {
            if (!Playable || inRound || !playBlock.Button.isActiveAndEnabled ||
                (!heldFree && (!Bet.Ready || heldStake <= 0m || KnownBalance < heldStake)))
            {
                CancelPlayHold();
                return;
            }
            Press();
        }

        internal void CancelPlayHold()
        {
            if (spaceHeld) waitForSpaceRelease = true;
            heldRound = HeldRound.None;
            heldGrant = null;
            playPointer = null;
            spaceHeld = pointerStopsAuto = false;
            if (!boostHeld) return;
            boostHeld = false;
            if (classicMenu.SpinSpeed != 2) ApplySpinSpeed();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) CancelPlayHold();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) CancelPlayHold();
        }

        private void Press()
        {
            if (consumedClickFrame == Time.frameCount || !isActiveAndEnabled) return;
            if (Auto.Running)
            {
                StopAuto();
                return;
            }

            if (inRound || Asking || !Playable)
                return;

            if (spaceHeld || boostHeld || PressedPlay)
            {
                if (heldRound == HeldRound.Requested || heldRound == HeldRound.Playing) return;
                heldRound = HeldRound.Requested;
            }

            if (FreeSpins.Playing)
                OnFreeSpin.Invoke();
            else if (Bet.Ready)
                OnPlay.Invoke(Bet.TotalText);
        }

        // A press on any of it is what it was opened for.
        private void HandleNavbar(ENavbarButton kind) => MenuOpen = false;

        private void HandleBet()
        {
            if (!built)
                return;

            betBlock.Refresh();
            betWindow.Refresh();
            if (Skin.Classic)
                ShowWin(shownWin);
            OnBetChanged.Invoke(Bet.Text);
        }

        private void BindKeys()
        {
            if (!Application.isPlaying || keys.Count > 0)
                return;

            if (bindHotkeys)
            {
                BindOwn(KeyCode.Space, "slot.play", playBlock.Button);
                BindOwn(KeyCode.UpArrow, "slot.key_level_up", betBlock.Up);
                BindOwn(KeyCode.DownArrow, "slot.key_level_down", betBlock.Down);
                BindOwn(KeyCode.B, "slot.bet_amount", betBlock.Open);
                if (allowAuto)
                    BindOwn(KeyCode.W, "slot.auto", autoBlock.Button);
                BindOwn(KeyCode.M, "slot.menu", menuButton);
                if (offerFreeSpins)
                    BindOwn(KeyCode.F, "slot.free_spins", freeBadge.Button);
            }

            // What these press is in the bet window, which is not there to be pressed.
            foreach (var stepper in steppers)
            {
                var setting = stepper;
                string label = Translator.Label(setting.Label ?? string.Empty);
                stepKeys.Add((
                    BindSetting(setting.LessKey, label + " -", () => setting.Less, () => setting.CanLess),
                    BindSetting(setting.MoreKey, label + " +", () => setting.More, () => setting.CanMore)));
            }
            if (betWindow.IsOpen)
                betWindow.MarkSteps(stepKeys, MarkButton);

            foreach (var own in ownKeys)
                BindKey(own.Key, own.Label, own.Button);

            SyncKeys();
            dirty = true;
        }

        private Hotkey BindSetting(KeyCode key, string label, System.Func<System.Action> action, System.Func<System.Func<bool>> can)
        {
            if (key == KeyCode.None || ownKeys.Exists(own => own.Key == key && own.Button != null))
                return null;

            var binding = Hotkeys.Bind(key, label, () =>
            {
                var may = can();
                if (!inRound && !Auto.Running && (may == null || may()))
                    action()?.Invoke();
            });
            keys.Add(binding);
            return binding;
        }

        // The page's, unless the game has put the key to a use of its own.
        private void BindOwn(KeyCode key, string label, Button button)
        {
            if (!ownKeys.Exists(own => own.Key == key && own.Button != null))
                BindKey(key, label, button);
        }

        private void DropKeys()
        {
            CancelPlayHold();
            playSpace = null;
            foreach (var key in keys)
                key?.Dispose();
            keys.Clear();
            stepKeys.Clear();

            foreach (var mark in marks)
            {
                if (mark != null)
                    mark.Follow(null);
            }
            marks.Clear();
        }

        // ------------------------------------------------------------------ the server

        private void Listen(bool on)
        {
            if (on)
            {
                var manager = StateManager.Inst;
                if (!followState || heard != null || manager == null || manager.Events == null || !Application.isPlaying)
                    return;

                heard = manager.Events;
                heard.OnSystem.AddListener(HandleSystem);
                heard.OnBalance.AddListener(HandleBalance);
                heard.OnHistory.AddListener(HandleHistory);
                heard.OnGameHistory.AddListener(HandleRound);
                heard.OnError.AddListener(HandleError);
                heard.OnFreespin.AddListener(HandleFreespin);
                return;
            }

            if (heard == null)
                return;

            heard.OnSystem.RemoveListener(HandleSystem);
            heard.OnBalance.RemoveListener(HandleBalance);
            heard.OnHistory.RemoveListener(HandleHistory);
            heard.OnGameHistory.RemoveListener(HandleRound);
            heard.OnError.RemoveListener(HandleError);
            heard.OnFreespin.RemoveListener(HandleFreespin);
            heard = null;
        }

        // What the state already holds, for a page that arrived after the server spoke. The state's own objects are never null,
        // so it is what is in them that says whether anything came.
        private void Fill()
        {
            if (!Application.isPlaying)
            {
                // A page being laid out rather than played: figures of the shape real ones have.
                Bet.Configure(0.1m, 100m, 2, new[] { 0.5m, 1m, 2m, 5m, 10m, 25m, 50m });
                Bet.Set(FirstLevel);
                balance = 1000m;
                currency = "usd";
                currencyImage = null;
                betBlock.ShowCoin(currency);
                ShowBalance();
                return;
            }

            if (heard == null)
            {
                // Nothing has been said yet: not the figures the page was laid out with either, which a prefab was saved with.
                betBlock.ShowCoin(currency);
                return;
            }

            var state = StateManager.Inst.MainState;
            betBlock.ShowCoin(currency);
            if (state.BalanceState != null && !string.IsNullOrEmpty(state.BalanceState.Balance))
                HandleBalance(state.BalanceState);
            if (state.SystemState != null && !string.IsNullOrEmpty(state.SystemState.MinBet))
                HandleSystem(state.SystemState);

            if (state.FreespinInfo != null && state.FreespinInfo.Left > 0)
                HandleFreespin(state.FreespinInfo);

            if (history.IsShared)
            {
                // The state keeps rounds newest first; the strip takes them oldest first.
                var rounds = new List<GameHistoryDto>(state.GameHistory);
                rounds.Reverse();
                history.Set(rounds);
            }
            else
            {
                history.Set(state.History);
            }
        }

        private void HandleSystem(SystemDto system)
        {
            if (system == null)
                return;

            HandleRunning(system);

            if (string.IsNullOrEmpty(system.MinBet))
                return;

            List<decimal> levels = null;
            if (system.BetLevels != null)
            {
                levels = new List<decimal>();
                foreach (var level in system.BetLevels)
                    levels.Add(SlotBet.Parse(level));
            }

            decimal before = Bet.Amount;
            Bet.Configure(
                SlotBet.Parse(system.MinBet),
                SlotBet.Parse(system.MaxBet),
                system.DecimalPoints ?? 8,
                levels);

            // The first time, or one that is less than may be bet any more.
            if (before <= 0m || before < Bet.Lowest)
                Bet.Set(FirstLevel);
        }

        // The least of the levels that may be bet: those under the minimum are not among them.
        private decimal FirstLevel => Bet.Levels.Count > 0 ? Bet.Levels[0] : Bet.Lowest;

        // In a single game the server says it is running from the bet to the win, which are one after the other in most games
        // and are not where the player has something to do between them: boxes to open, a card to take, a cash out. In a
        // shared one it speaks of everybody's round, and says nothing about this player's bet.
        private void HandleRunning(SystemDto system)
        {
            if (!system.GameType.HasValue || system.GameType.Value != EGameType.SINGLE)
                return;

            if (system.Running)
            {
                if (inRound)
                {
                    accepted = true;
                    return;
                }

                CancelPlayHold();
                // Nobody here began it, so it is one from before the page was opened. Its stake is off the balance already.
                inRound = true;
                accepted = true;
                resumed = true;
                freeRound = false;
                OnRoundResumed.Invoke();
                return;
            }

            // Over, and a game that knows nothing of resuming would leave Play off for good.
            if (inRound && resumed)
                Release();
        }

        private void HandleBalance(BalanceDto value)
        {
            if (value == null)
                return;

            // Another coin: the stake was in the last one, so it starts again at this one's own.
            bool changed = !string.IsNullOrEmpty(currency) && !string.IsNullOrEmpty(value.Currency) && currency != value.Currency;

            balance = SlotBet.Parse(value.Balance);
            currency = value.Currency;
            currencyImage = value.CurrencyImage;

            // Its limits and its stake were the last coin's as well.
            if (changed)
            {
                CancelPlayHold();
                EndAuto(ESlotAutoStop.Asked, false);
                restoreBet = false;
            }

            if (changed && heard != null)
                Bet.Set(FirstLevel);

            ShowFreeSpins();

            if (inRound)
                balanceWaiting = true;
            else
                ShowBalance();
        }

        internal void ShowBalance()
        {
            if (!built || inRound || balanceWaiting)
                return;

            string text = balance.ToString(CultureInfo.InvariantCulture);
            if (Bet.Ready)
                text = Bet.Format(balance);
            DisplayBalance(text);
        }

        private void DisplayBalance(string text)
        {
            if (Skin.Classic)
                text = classicMenu != null && !classicMenu.BalanceVisible ? "••••••" : SlotClassic.Figure(text);
            balanceBlock?.Show(string.IsNullOrEmpty(currency) ? string.Empty : text, currency, currencyImage);
            Refit();
        }

        private void HandleHistory(HistoryDto value)
        {
            if (history.IsShared || value == null)
                return;

            answered = true;
            if (inRound)
                heldBets.Add(value);
            else
                history.Add(value);
        }

        private void HandleRound(GameHistoryDto value)
        {
            if (!history.IsShared || value == null)
                return;

            answered = true;
            if (inRound)
                heldRounds.Add(value);
            else
                history.Add(value);
        }

        // An error before the server has taken the bet is the bet being refused. After that it is about something else - an action
        // of the round's own that was not allowed, say - and the round goes on.
        private void HandleError(ErrorDto error)
        {
            CancelPlayHold();
            // Whatever it was, the player is the one to go on after it.
            bool funds = error != null && error.Message == "insufficient_funds";
            EndAuto(funds ? ESlotAutoStop.InsufficientFunds : ESlotAutoStop.Error);

            if (inRound && !answered && !accepted)
                CancelRound();
        }
    }
}
