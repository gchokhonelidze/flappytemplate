using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FlappyTemplate
{
    // The coin beside an amount: the skin's own, else the server's picture of it, else a gold disc with the first letter of
    // its code until there is one.
    internal class SlotCoin
    {
        private RoundedBox disc;
        private Image picture;
        private TextMeshProUGUI letter;
        private string url;
        private Sprite remote;

        public RectTransform Rect => disc.rectTransform;

        public void Build(Transform parent)
        {
            disc = UiWindowParts.Box(parent, "Coin");
            disc.raycastTarget = false;
            picture = UiWindowParts.Picture(disc.transform, "Picture");
            picture.preserveAspect = true;
            letter = UiSlotParts.Label(disc.transform, "Letter", 14f, TextAlignmentOptions.Center, true);
            UiWindowParts.Stretch(letter.rectTransform, 2f, 1f, 2f, 1f);
        }

        public void Place(float x, float y, float size)
        {
            UiSlotParts.Place(disc, x, y, size, size);
            disc.SetCornerRadius(size * 0.5f);
        }

        public void Show(UiSlotSkin skin, string currency, string address)
        {
            // No coin yet, no disc: a blank one is drawn money nobody can name.
            bool any = !string.IsNullOrEmpty(currency);
            if (disc.gameObject.activeSelf != any)
                disc.gameObject.SetActive(any);

            letter.text = any ? currency.Substring(0, 1).ToUpperInvariant() : string.Empty;
            UiSlotParts.Ink(letter, skin, new Color(0.29f, 0.19f, 0.02f));

            if (url != address)
            {
                url = address;
                remote = null;

                if (!string.IsNullOrEmpty(address) && Application.isPlaying)
                {
                    UiRemoteImage.Load(address, sprite =>
                    {
                        // The coin may have changed, or the layout gone, while it was on its way.
                        if (disc == null || url != address || sprite == null)
                            return;

                        remote = sprite;
                        Paint(skin);
                    });
                }
            }

            Paint(skin);
        }

        private void Paint(UiSlotSkin skin)
        {
            var sprite = skin.Coin != null ? skin.Coin : remote;
            bool own = skin.Coin != null;

            picture.sprite = sprite;
            picture.gameObject.SetActive(sprite != null);
            letter.gameObject.SetActive(sprite == null);

            // Some coins' pictures are a black outline, which a dark bar would swallow: the server's are drawn on a pale disc,
            // which the round coloured ones cover anyway. The skin's own needs nothing behind it.
            float inset = own ? 0f : 2f;
            UiWindowParts.Stretch(picture.rectTransform, inset, inset, inset, inset);

            disc.FillGradientMode = EFillGradient.None;
            disc.FillColor = own ? Color.clear : remote != null ? new Color(0.96f, 0.95f, 0.92f) : new Color(0.96f, 0.76f, 0.26f);
            disc.SetBorderSize(0f);
            disc.EdgeSoftness = 1.25f;
        }
    }
}
