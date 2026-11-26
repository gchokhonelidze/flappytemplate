using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FlappyTemplate.Editor
{
    // Two entries in GameObject > UI (Canvas) > FlappyBet.
    //
    // Slot Game is how a game is started: everything a scene needs to be one, and nothing it already has. The template's three
    // prefabs are put in by hand otherwise, and a scene missing one of them fails in ways that do not say so - no toasts, a
    // page that never fills in, buttons that do nothing.
    //
    // Slot Layout is the page alone, for a canvas of the game's own. The canvas-finding and reparenting are RoundedBoxMenu's, as
    // they are for every other entry in the group.
    public static class UiSlotLayoutMenu
    {
        // After the history strip and the navbar, which it is made of, with a separator between.
        private const int MenuPriority = FlappyBetMenu.Priority + 50;

        private const string Prefabs = "Packages/com.biznetx.flappytemplate/Runtime/Prefabs/";

        [MenuItem(FlappyBetMenu.Group + "Slot Game", false, MenuPriority)]
        private static void CreateSlotGame()
        {
            Add<StateManager>("FlappyManager");
            Add<UiManager>("FlappyCanvas");
            var layout = Add<UiSlotLayout>("FlappySlot");
            RoundedBoxMenu.EnsureEventSystem(StageUtility.GetCurrentStageHandle());

            Undo.SetCurrentGroupName("Create Slot Game");
            if (layout != null)
                Selection.activeGameObject = layout.gameObject;
        }

        // The prefab with this component on it, unless the scene already has one.
        private static T Add<T>(string name) where T : Component
        {
            var existing = Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
            if (existing != null)
                return existing;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + name + ".prefab");
            if (prefab == null)
            {
                Debug.LogError("Slot Game: " + Prefabs + name + ".prefab is missing from the package.");
                return null;
            }

            var made = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(made, "Create " + name);
            return made.GetComponentInChildren<T>(true);
        }

        [MenuItem(FlappyBetMenu.Group + "Slot Layout", false, MenuPriority + 1)]
        private static void CreateSlotLayout(MenuCommand command)
        {
            var parent = RoundedBoxMenu.ResolveParent(command.context as GameObject);
            var created = ObjectFactory.CreateGameObject("Slot Layout", typeof(RectTransform), typeof(UiSlotLayout));

            GameObjectUtility.EnsureUniqueNameForSibling(created);
            RoundedBoxMenu.Parent(created, parent);
            RoundedBoxMenu.Stretch((RectTransform)created.transform);

            created.GetComponent<UiSlotLayout>().Rebuild();

            Undo.SetCurrentGroupName("Create Slot Layout");
            Selection.activeGameObject = created;
        }
    }
}
