using System.Collections;
using UnityEngine;

namespace FlappyTemplate
{
    // The least a slot game does with the page: build it, hear Play, begin the round, and end it when the reels stop. There is
    // no server here, so a second's wait stands in for the reels and a coin toss for the outcome.
    //
    // Drop it on an empty RectTransform that fills a canvas, with a StateManager in the scene or without one, and press play.
    // With none the page has no limits to go by, so the example hands it some.
    [AddComponentMenu("UI/Ui Slot Layout Example")]
    [RequireComponent(typeof(RectTransform))]
    public class UiSlotLayoutExample : MonoBehaviour
    {
        [Tooltip("Leave empty for Classic. Assign a skin for the skinned layout.")]
        [SerializeField]
        private UiSlotSkin skin;

        [Tooltip("Puts a setting of the game's own in the bet window.")]
        [SerializeField]
        private bool settings = true;

        private UiSlotLayout layout;
        private GameObject gameDialog;
        private int lines = 10;

        void Start()
        {
            layout = UiSlotLayout.Create(transform, "Slot Layout", skin);
            // For illustrated rules, import the Native How to Play sample and attach
            // NativeHowToPlayExample to the layout GameObject. This text is the fallback.
            layout.GameInstructions = "Choose a stake and press Play. This example uses a coin toss.";
            // Read layout.ShowGameHints again in layout.OnGameHintsChanged when the stage has hints.

            // A game leaves this to ON_SYSTEM.
            layout.Bet.Configure(0.1m, 100m, 2, new[] { 0.5m, 1m, 2m, 5m, 10m, 25m, 50m });
            layout.Bet.Set(1m);

            // A game's own setting beside the bet. Nothing has to be told when the value changes: it is asked for.
            if (settings)
            {
                layout.AddStepper(new SlotStepper
                {
                    Label = "Lines",
                    Value = () => lines.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    Less = () => lines--,
                    More = () => lines++,
                    CanLess = () => lines > 1,
                    CanMore = () => lines < 20,
                });
            }

            layout.OnPlay.AddListener(Play);
            // Optional for Classic. A SkipSpin() receiver on layout.gameObject can fast-forward
            // the current animation. Keep all round submission in the existing Play listener.
            // layout.SetPlayOnPointerDown(true);
        }

        // Optional. Pass a panel owned by the game, with a raycast-blocking backdrop above the bar.
        public void OpenDialog(GameObject panel)
        {
            if (panel == null || layout == null || !layout.TryBeginGameModal())
                return;

            gameDialog = panel;
            panel.SetActive(true);
        }

        // Connect every close button and cancel path to this method.
        public void CloseDialog()
        {
            if (ReferenceEquals(gameDialog, null))
                return;

            var panel = gameDialog;
            gameDialog = null;
            if (panel != null)
                panel.SetActive(false);
            if (layout != null)
                layout.EndGameModal();
        }

        void OnDisable() => CloseDialog();

        private void Play(string amount)
        {
            // Nothing can be pressed from here, and what the server answers with waits.
            layout.BeginRound();

            // Emitter.Inst.OnBet(new[] { new BetDto { Id = "default", Amount = amount } }, new { Lines = lines });
            Debug.Log("Slot layout example: a bet of " + amount);
            StartCoroutine(Reels());
        }

        private IEnumerator Reels()
        {
            // The game can use layout.SpinSpeed to choose its own presentation.
            yield return new WaitForSecondsRealtime(1f);

            // The reels have stopped: the outcomes, the balance and the win are shown, and Play is back.
            bool won = Random.value > 0.5f;
            layout.EndRound(won ? layout.Bet.Total * 2m : 0m);
        }
    }
}
