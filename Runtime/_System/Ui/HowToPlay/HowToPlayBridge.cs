using UnityEngine;

namespace FlappyTemplate
{
    // What HowToPlay.jslib calls back into. SendMessage needs a named object to aim at, and a static class is
    // not one. Made by HowToPlay the first time the dialog opens, so there is nothing to add to a scene.
    [AddComponentMenu("")]
    internal class HowToPlayBridge : MonoBehaviour
    {
        public void OnViewMore(string id) => HowToPlay.HandleViewMore(id);

        public void OnClosed(string _) => HowToPlay.HandleClosed();
    }
}
