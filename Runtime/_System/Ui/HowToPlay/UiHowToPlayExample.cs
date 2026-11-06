using UnityEngine;
using UnityEngine.InputSystem;

namespace FlappyTemplate
{
    // The how-to-play dialog without a server behind it. Drop it on anything in a scene with the FlappyManager
    // prefab and make a WebGL build - the page draws the dialog, so the editor only logs. H opens it, and the
    // navbar's "?" does the same.
    //
    // Send Sample Slides pushes two slides through Incoming.OnData, the road a real packet takes, so everything
    // past the socket is the real thing. One slide has html in its long form, already filled in, which is what
    // the server's answer to View more would have written there.
    [AddComponentMenu("UI/Ui How To Play Example")]
    public class UiHowToPlayExample : MonoBehaviour
    {
        private const string Sample =
            "{\"EventName\":\"ON_HOWTOPLAY\",\"Data\":{\"Slides\":["
            + "{\"Id\":1,\"SlideNumber\":1,\"Title\":\"Drop the ball\",\"Preview\":\"Pick a stake and press Bet.\",\"IsHtml\":true,\"HasContent\":true,"
            + "\"Content\":\"<h4>Payouts</h4><p>The slot the ball lands in sets the <b>multiplier</b>.</p>\"},"
            + "{\"Id\":2,\"SlideNumber\":2,\"Title\":\"Fairness\",\"Preview\":\"Every result can be checked from the fairness window.\",\"IsHtml\":false,\"HasContent\":false}"
            + "]}}";

        void OnEnable()
        {
            HowToPlay.OnOpened += Opened;
            HowToPlay.OnClosed += Closed;
        }

        void OnDisable()
        {
            HowToPlay.OnOpened -= Opened;
            HowToPlay.OnClosed -= Closed;
        }

        void Start()
        {
            SendSampleSlides();
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.hKey.wasPressedThisFrame)
                HowToPlay.Show();
        }

        [ContextMenu("Send Sample Slides")]
        public void SendSampleSlides()
        {
            var incoming = FindFirstObjectByType<Incoming>();
            if (incoming == null)
            {
                Debug.LogWarning("UiHowToPlayExample: no Incoming in the scene. It comes with the FlappyManager prefab.");
                return;
            }

            incoming.OnData(Sample);
        }

        private void Opened() => Debug.Log("How to play: opened.");

        private void Closed() => Debug.Log("How to play: closed.");
    }
}
