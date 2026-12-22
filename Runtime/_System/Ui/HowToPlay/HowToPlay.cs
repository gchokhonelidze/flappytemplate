#nullable enable

using System;
using System.Globalization;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace FlappyTemplate
{
    // The game's how-to-play slides, shown as a dialog the page draws over the canvas.
    //
    //     HowToPlay.Show();
    //
    // The slides are html written in the admin panel, per game and per language, and a canvas has no way to
    // lay out html. So this half holds the data and the page draws it: HowToPlay.jslib builds the dialog and
    // puts each slide in a sandboxed iframe, where the html can neither run a script nor reach the player's
    // session.
    //
    // How the data arrives is the part worth knowing. The init sends ON_HOWTOPLAY only to a player whose
    // "howtoplay" setting is not 1, so a slide list may never come unasked. Show therefore asks with HOWTOPLAY
    // when nothing has been heard, and opens when the answer lands. A slide's long form is left out of the
    // listing and is asked for with HOWTOPLAY_CONTENT the first time the player presses View more.
    //
    // Outside a WebGL build there is no page to draw on, so Show says so in the console and nothing opens.
    public static class HowToPlay
    {
        private const string BridgeName = "HowToPlay Bridge";

        private static HowToPlayBridge? bridge;
        private static MainEvents? watched;

        // Pressed before the server had said what the slides are, so the answer is what opens the dialog.
        private static bool openOnAnswer;

        /// <summary>Whether the dialog is on screen.</summary>
        public static bool IsOpen { get; private set; }

        /// <summary>The dialog went up. A fair place to pause something the player should not miss.</summary>
        public static event Action? OnOpened;

        /// <summary>The dialog came down, whichever way the player closed it.</summary>
        public static event Action? OnClosed;

        /// <summary>The server has answered and this game has no slides. What the navbar's button hides on.
        /// Nothing heard yet is not this: the slides may simply not have been sent.</summary>
        public static bool IsKnownEmpty
        {
            get
            {
                var state = State;
                return state != null && state.Received && state.Slides.Count == 0;
            }
        }

        private static HowToPlayDto? State
        {
            get
            {
                var manager = StateManager.Inst;
                return manager != null && manager.MainState != null ? manager.MainState.HowToPlay : null;
            }
        }

        /// <summary>Opens the dialog, asking the server for the slides first if it has not sent them.</summary>
        public static void Show() => ShowWithAccent(null);

        internal static void ShowClassic(Color accent) => ShowWithAccent("#" + ColorUtility.ToHtmlStringRGB(accent));

        private static string? classicAccent;

        internal static void CancelClassic()
        {
            if (classicAccent != null && (openOnAnswer || IsOpen))
                Close();
        }

        private static void ShowWithAccent(string? accent)
        {
            classicAccent = accent;
            var state = State;
            if (state == null)
            {
                Debug.LogWarning("HowToPlay: no StateManager in the scene, so there is nothing to show.");
                return;
            }

            Watch();

            if (!state.Received)
            {
                openOnAnswer = true;
                Emitter.Inst?.OnHowToPlay();
                return;
            }

            Open(state);
        }

        /// <summary>Closes the dialog. Nothing happens if it is not open.</summary>
        public static void Close()
        {
            openOnAnswer = false;

#if UNITY_WEBGL && !UNITY_EDITOR
            if (IsOpen)
                HowToPlayCloseJS();
#endif
        }

        private static void Open(HowToPlayDto state)
        {
            if (state.Slides.Count == 0)
            {
                Debug.LogWarning("HowToPlay: the server has no slides for this game in this language.");
                return;
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            EnsureBridge();

            var json = Utils.Serialize(new
            {
                Rtl = IsRightToLeft(Translator.Locale),
                ClassicAccent = classicAccent,
                Labels = new
                {
                    Title = Translator.T("how_to_play.title"),
                    Close = Translator.T("how_to_play.close"),
                    ViewMore = Translator.T("how_to_play.view_more"),
                    ViewLess = Translator.T("how_to_play.view_less"),
                },
                state.Slides,
            });

            if (HowToPlayOpenJS(BridgeName, json))
                HandleOpened();
#else
            Debug.Log($"HowToPlay: {state.Slides.Count} slide(s) received. The dialog is drawn by the page, so only a WebGL build shows it.");
#endif
        }

        private static void HandleOpened()
        {
            // Already up: the slides were refilled, and nothing about the dialog being open has changed.
            if (IsOpen)
                return;

            IsOpen = true;
            SetGameKeyboard(false);
            OnOpened?.Invoke();
        }

        private static bool IsRightToLeft(ELocale locale) =>
            locale == ELocale.ar_AE || locale == ELocale.ur_PK || locale == ELocale.fa_IR;

        // Follows the events object rather than a flag, since a scene reload makes a new StateManager with a
        // new MainEvents and a flag would leave this listening to the old one.
        private static void Watch()
        {
            var manager = StateManager.Inst;
            if (manager == null || manager.Events == null || manager.Events == watched)
                return;

            if (watched != null)
            {
                watched.OnHowToPlay.RemoveListener(HandleSlides);
                watched.OnHowToPlayContent.RemoveListener(HandleContent);
            }

            watched = manager.Events;
            watched.OnHowToPlay.AddListener(HandleSlides);
            watched.OnHowToPlayContent.AddListener(HandleContent);
        }

        private static void HandleSlides(HowToPlayDto state)
        {
            // A RELOAD sends the slides again while the dialog may be up, and it refills from the new list.
            if (!openOnAnswer && !IsOpen)
                return;

            openOnAnswer = false;

            if (state.Slides.Count == 0)
            {
                Close();
                Debug.LogWarning("HowToPlay: the server has no slides for this game in this language.");
                return;
            }

            Open(state);
        }

        private static void HandleContent(HowToPlayContentDto content)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (IsOpen)
                HowToPlayContentJS(content.Id.ToString(CultureInfo.InvariantCulture), content.Content ?? string.Empty);
#endif
        }

        // ------------------------------------------------------------------ what the page says back

        internal static void HandleViewMore(string id)
        {
            if (long.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
                Emitter.Inst?.OnHowToPlayContent(value);
        }

        internal static void HandleClosed()
        {
            if (!IsOpen)
                return;

            IsOpen = false;
            SetGameKeyboard(true);
            OnClosed?.Invoke();
        }

        // Unity listens for keys on the whole window by default, so without this a space bar pressed while
        // reading the dialog would still reach the game and place a bet behind it.
        private static void SetGameKeyboard(bool on)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.captureAllKeyboardInput = on;
#endif
        }

        // The object the page's SendMessage is aimed at, made when the dialog is first opened. Not hidden: the
        // page finds it by name, and it has to survive a scene change while the dialog it answers for is up.
        private static void EnsureBridge()
        {
            if (bridge != null)
                return;

            var host = new GameObject(BridgeName);
            UnityEngine.Object.DontDestroyOnLoad(host);
            bridge = host.AddComponent<HowToPlayBridge>();
        }

        // Statics outlive a play session when the editor is set to skip the domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear()
        {
            bridge = null;
            watched = null;
            openOnAnswer = false;
            IsOpen = false;
            OnOpened = null;
            OnClosed = null;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern bool HowToPlayOpenJS(string objectName, string json);

        [DllImport("__Internal")]
        private static extern void HowToPlayContentJS(string id, string content);

        [DllImport("__Internal")]
        private static extern void HowToPlayCloseJS();
#endif
    }
}
