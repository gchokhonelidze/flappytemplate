using UnityEngine;
using UnityEngine.UI;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace FlappyTemplate
{
    // What a window needs to know about the screen it is on.
    //
    // PixelRatio is how many device pixels make one pixel as a page measures them. A phone draws three device pixels
    // for each one, so "14px" has to be worked out through this or text would be a third of the size there. Anywhere
    // but a browser there is no such thing as a CSS pixel, and a pixel is a pixel.
    internal static class UiWindowScreen
    {
        private static float ratio = 1f;
        private static int measuredWidth = -1;
        private static int measuredHeight = -1;

        private static bool touchMeasured;
        private static bool touch;

        public static float PixelRatio
        {
            get
            {
                // Asked of the page only when the screen changes, since every open window reads this every frame. A
                // browser zoom changes the ratio, and it changes the screen's size in device pixels along with it.
                if (Screen.width != measuredWidth || Screen.height != measuredHeight)
                {
                    measuredWidth = Screen.width;
                    measuredHeight = Screen.height;
                    ratio = MeasureRatio();
                }

                return ratio;
            }
        }

        /// <summary>Whether a finger is what presses things here. A browser is asked about its input hardware, the same
        /// question the anti-aliasing policy asks, so a touch laptop with a mouse counts as a mouse.</summary>
        public static bool IsTouch
        {
            get
            {
                if (!touchMeasured)
                {
                    touchMeasured = true;
                    touch = MeasureTouch();
                }

                return touch;
            }
        }

        /// <summary>Grows the area of a graphic that takes a press until it is at least this many screen pixels each
        /// way. Drawing is not affected, and a side that is already big enough is left alone.</summary>
        public static void GrowTapArea(Graphic graphic, float pixels)
        {
            var canvas = graphic.canvas;
            var root = canvas != null ? canvas.rootCanvas : null;

            if (root == null)
                return;

            var rootScale = root.transform.lossyScale;
            var scale = graphic.rectTransform.lossyScale;

            if (rootScale.x <= 0f || rootScale.y <= 0f)
                return;

            // What one of the graphic's own units comes to on screen, the same way the window works out its scale.
            float pixelsX = root.scaleFactor * (scale.x / rootScale.x) / PixelRatio;
            float pixelsY = root.scaleFactor * (scale.y / rootScale.y) / PixelRatio;

            if (pixelsX <= 0f || pixelsY <= 0f)
                return;

            var size = graphic.rectTransform.rect.size;
            float growX = Mathf.Max(0f, (pixels / pixelsX - size.x) * 0.5f);
            float growY = Mathf.Max(0f, (pixels / pixelsY - size.y) * 0.5f);

            // Negative padding is what makes the area larger than the rect.
            var wanted = new Vector4(-growX, -growY, -growX, -growY);

            if (graphic.raycastPadding != wanted)
                graphic.raycastPadding = wanted;
        }

        private static float MeasureRatio()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            float measured = CanvasPixelRatioJS();
            return measured > 0f ? measured : 1f;
#else
            return 1f;
#endif
        }

        private static bool MeasureTouch()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return IsMobileBrowserJS() == 1;
#else
            // The simulated device's answer, in the editor's Device Simulator: the Game view has none of its own.
            return UnityEngine.Device.Application.isMobilePlatform;
#endif
        }

        // Statics outlive a play session when the editor is set to skip the domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear()
        {
            ratio = 1f;
            measuredWidth = -1;
            measuredHeight = -1;
            touchMeasured = false;
            touch = false;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern float CanvasPixelRatioJS();

        [DllImport("__Internal")]
        private static extern int IsMobileBrowserJS();
#endif
    }
}
