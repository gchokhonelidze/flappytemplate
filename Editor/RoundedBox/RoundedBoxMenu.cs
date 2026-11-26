using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace FlappyTemplate.Editor
{
    // Puts Rounded Box in GameObject > UI (Canvas) > FlappyBet, and makes it behave like Image and Panel: a
    // canvas and an EventSystem appear if the scene has none, the object lands under whatever was
    // right-clicked, and one undo takes the whole lot back out.
    //
    // The steps below are the ones UGUI's own menu runs, rewritten here because its MenuOptions class is
    // internal. Anything that skips them - a plain new GameObject with the component added - leaves the
    // object unparented, at the wrong layer, and outside the undo group. Every other menu in this folder
    // calls them rather than keeping a second copy.
    public static class RoundedBoxMenu
    {
        // First in the group, since a box is what everything else here is built out of.
        private const int MenuPriority = FlappyBetMenu.Priority;

        private const string UiLayerName = "UI";

        // Wide enough to read as a box rather than a swatch, and rounded on arrival so what the component
        // is for is obvious without touching a field. No border: an unwanted one is a nuisance to clear,
        // and Image sets the same precedent by starting as a plain white rect.
        private static readonly Vector2 DefaultSize = new Vector2(200f, 120f);
        private const float DefaultRadius = 16f;

        [MenuItem(FlappyBetMenu.Group + "Rounded Box", false, MenuPriority)]
        private static void CreateRoundedBox(MenuCommand command)
        {
            var box = CreateBox(command);

            // Collapses the canvas, the EventSystem and the box itself into one entry, so a single undo
            // leaves the scene as it was found.
            Undo.SetCurrentGroupName("Create Rounded Box");
            Selection.activeGameObject = box;
        }

        [MenuItem(FlappyBetMenu.Group + "Rounded Box with Image", false, MenuPriority + 1)]
        private static void CreateRoundedBoxWithImage(MenuCommand command)
        {
            var box = CreateBox(command);
            AddMaskedImage(box.GetComponent<RoundedBox>());

            Undo.SetCurrentGroupName("Create Rounded Box with Image");
            Selection.activeGameObject = box;
        }

        private static GameObject CreateBox(MenuCommand command)
        {
            var parent = ResolveParent(command.context as GameObject);

            // ObjectFactory rather than new GameObject: it registers the creation for undo and applies
            // whatever component defaults the project has set up.
            // CanvasRenderer named outright rather than left to RequireComponent: without one the graphic
            // has nothing to draw through, and it cannot be put back from the inspector afterwards.
            var box = ObjectFactory.CreateGameObject("Rounded Box", typeof(RectTransform), typeof(CanvasRenderer), typeof(RoundedBox));
            box.GetComponent<RoundedBox>().SetCornerRadius(DefaultRadius);

            var rectTransform = (RectTransform)box.transform;
            rectTransform.sizeDelta = DefaultSize;

            GameObjectUtility.EnsureUniqueNameForSibling(box);
            Parent(box, parent);
            return box;
        }

        /// <summary>Builds the rig that clips a picture to a box's rounded corners, and returns the image.</summary>
        // Three parts have to agree for this to look right, which is why it is a button rather than a note
        // in the documentation: the Mask that does the clipping, the image beneath it, and the overlay that
        // puts the border back on top of the image the mask just let through.
        public static GameObject AddMaskedImage(RoundedBox box)
        {
            if (box == null)
                return null;

            var mask = box.GetComponent<Mask>();
            if (mask == null)
                mask = Undo.AddComponent<Mask>(box.gameObject);

            // The box has to keep drawing itself: its fill is what the picture sits on, and with this off
            // the mask writes a stencil and no colour at all.
            if (!mask.showMaskGraphic)
            {
                Undo.RecordObject(mask, "Show Mask Graphic");
                mask.showMaskGraphic = true;
            }

            var image = ObjectFactory.CreateGameObject("Image", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            Undo.SetTransformParent(image.transform, box.transform, string.Empty);
            Stretch((RectTransform)image.transform);
            image.layer = box.gameObject.layer;
            GameObjectUtility.EnsureUniqueNameForSibling(image);

            EnsureBorderOverlay(box);

            Undo.SetCurrentGroupName("Add Masked Image");
            return image;
        }

        /// <summary>Adds a particle system that spawns from this box's border, and returns it.</summary>
        // Set up as a fire because that is the effect worth the trouble of a preset - everything about it
        // has to be sized against the box, and canvas units are hundreds where a particle system's defaults
        // assume metres. A speed of 1 and a size of 1 on a 200 unit card is an invisible effect, and the
        // usual conclusion is that the shape is not working.
        public static GameObject AddBorderParticles(RoundedBox box)
        {
            if (box == null)
                return null;

            // Drawn through a UI mesh from the start. A particle system left to draw itself cannot be sorted
            // into a canvas - in front of every element or behind every one, and behind all of them in an
            // overlay canvas whatever the sorting layers say - which is a wall to walk into later rather
            // than a default worth keeping. Delete the renderer component to hand it back to the particle
            // system.
            var effect = ObjectFactory.CreateGameObject(
                "Border Particles",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(ParticleSystem),
                typeof(RoundedBoxBorderShape),
                typeof(UiParticleRenderer));
            Undo.SetTransformParent(effect.transform, box.transform, string.Empty);
            Stretch((RectTransform)effect.transform);
            effect.layer = box.gameObject.layer;
            GameObjectUtility.EnsureUniqueNameForSibling(effect);

            ConfigureFire(effect.GetComponent<ParticleSystem>(), box);
            effect.GetComponent<RoundedBoxBorderShape>().Rebuild();

            Undo.SetCurrentGroupName("Add Border Particles");
            return effect;
        }

        private static void ConfigureFire(ParticleSystem particles, RoundedBox box)
        {
            var rect = ((RectTransform)box.transform).rect;
            float scale = Mathf.Max(8f, Mathf.Min(Mathf.Abs(rect.width), Mathf.Abs(rect.height)));

            var main = particles.main;
            main.startLifetime = 0.7f;

            // Sent off along the shape's own normals, which the border mesh points away from the frame. The
            // drift below then carries them upward once they are clear of it.
            main.startSpeed = new ParticleSystem.MinMaxCurve(scale * 0.05f, scale * 0.18f);
            main.startSize = scale * 0.12f;
            main.startColor = new Color(1f, 0.78f, 0.35f, 1f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            // So a canvas scaler resizing the UI takes the fire with it rather than leaving it at the size
            // it was authored for.
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 600;

            var emission = particles.emission;
            emission.rateOverTime = 160f;

            var velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;

            // All three axes have to be the same kind of curve - a range on one and a single constant on
            // the others is rejected outright - so x and z are given ranges too rather than left at their
            // defaults. The sideways one is not padding either: a little wander is what stops the flames
            // rising in parallel lines.
            velocity.x = new ParticleSystem.MinMaxCurve(scale * -0.06f, scale * 0.06f);
            velocity.y = new ParticleSystem.MinMaxCurve(scale * 0.18f, scale * 0.45f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var colorOverLifetime = particles.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.92f, 0.6f), 0f),
                    new GradientColorKey(new Color(1f, 0.42f, 0.08f), 0.45f),
                    new GradientColorKey(new Color(0.35f, 0.06f, 0.01f), 1f),
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.15f),
                    new GradientAlphaKey(0f, 1f),
                });
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

            var sizeOverLifetime = particles.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            // Above the box it belongs to, for the canvases where this sorts at all - see the note the
            // inspector puts up for the ones where it does not.
            particles.GetComponent<ParticleSystemRenderer>().sortingOrder = 1;
        }

        /// <summary>Adds the child that draws this box's border above its content, or returns the existing one.</summary>
        // One overlay per box is enough - it draws the whole border - so a second call finds the first
        // rather than stacking another frame on top of it.
        public static GameObject EnsureBorderOverlay(RoundedBox box)
        {
            foreach (var existing in box.GetComponentsInChildren<RoundedBoxBorderOverlay>(true))
            {
                if (existing.Source == box)
                    return existing.gameObject;
            }

            var overlay = ObjectFactory.CreateGameObject("Border", typeof(RectTransform), typeof(CanvasRenderer), typeof(RoundedBox), typeof(RoundedBoxBorderOverlay));
            Undo.SetTransformParent(overlay.transform, box.transform, string.Empty);
            Stretch((RectTransform)overlay.transform);
            overlay.layer = box.gameObject.layer;
            overlay.transform.SetAsLastSibling();

            // Everything on it is copied from the box; this is only so the hierarchy shows the border
            // before the first frame gets a chance to run.
            overlay.GetComponent<RoundedBoxBorderOverlay>().Sync();
            return overlay;
        }

        /// <summary>Pins a rect to all four sides of its parent, with no offset and no scale of its own.</summary>
        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;

            // The offsets above settle x and y and say nothing about z, which reparenting will have left
            // at whatever kept the object still in the world - far behind the canvas, on a canvas that is
            // not at the world origin. Set last, since it is read back from what the offsets just decided.
            var position = rect.localPosition;
            rect.localPosition = new Vector3(position.x, position.y, 0f);
        }

        /// <summary>Where a new UI object created from this menu command belongs, making a canvas if needed.</summary>
        // Right-clicking anything already under a canvas nests the new box inside it, which is how the
        // rest of the UI menu behaves. Anything else - no selection, or a selection out in the 3D scene -
        // sends it to the canvas instead, since a Graphic outside one draws nothing at all.
        public static GameObject ResolveParent(GameObject context)
        {
            if (context != null && context.GetComponentInParent<Canvas>(true) != null)
                return context;

            return GetOrCreateCanvas();
        }

        private static GameObject GetOrCreateCanvas()
        {
            // Asking the stage rather than the scene is what keeps this working inside prefab mode: the
            // canvas of the prefab being edited is the one that should be found, not one left open in the
            // scene behind it.
            var stage = StageUtility.GetCurrentStageHandle();

            var existing = stage.FindComponentOfType<Canvas>();
            if (existing != null && existing.gameObject.activeInHierarchy)
                return existing.gameObject;

            var canvasObject = ObjectFactory.CreateGameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.layer = LayerMask.NameToLayer(UiLayerName);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            StageUtility.PlaceGameObjectInCurrentStage(canvasObject);

            var prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            if (prefabStage != null)
            {
                // A prefab stage has no scene root to drop it in, so the canvas goes under the prefab
                // itself - and it gets no EventSystem, which belongs to the scene rather than the asset.
                Undo.SetTransformParent(canvasObject.transform, prefabStage.prefabContentsRoot.transform, string.Empty);
            }
            else
            {
                EnsureEventSystem(stage);
            }

            return canvasObject;
        }

        internal static void EnsureEventSystem(StageHandle stage)
        {
            if (stage.FindComponentOfType<EventSystem>() != null)
                return;

            var eventSystem = ObjectFactory.CreateGameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            StageUtility.PlaceGameObjectInCurrentStage(eventSystem);
        }

        /// <summary>Reparents inside the current undo group and puts the child back at its parent's origin.</summary>
        // Undo.SetTransformParent rather than a plain parent assignment, so reparenting joins the undo
        // group with everything else; the rect is then zeroed because a RectTransform dropped into a new
        // parent keeps its old anchored position and can land off screen.
        public static void Parent(GameObject child, GameObject parent)
        {
            if (parent == null)
                return;

            Undo.SetTransformParent(child.transform, parent.transform, string.Empty);

            var rectTransform = child.transform as RectTransform;
            if (rectTransform != null)
            {
                // anchoredPosition3D rather than anchoredPosition, which is a Vector2 and leaves z behind.
                // Reparenting holds the object still in the world, and it was made at the world origin, so
                // under a Screen Space - Camera or World Space canvas z arrives as minus the plane distance
                // divided by the canvas scale - thousands of units, and the object is behind the camera.
                rectTransform.anchoredPosition3D = Vector3.zero;
                rectTransform.localRotation = Quaternion.identity;
                rectTransform.localScale = Vector3.one;
            }

            SetLayerRecursively(child, parent.layer);
        }

        private static void SetLayerRecursively(GameObject target, int layer)
        {
            target.layer = layer;
            foreach (Transform child in target.transform)
                SetLayerRecursively(child.gameObject, layer);
        }
    }
}
