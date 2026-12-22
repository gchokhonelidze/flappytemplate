using FlappyTemplate;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Attach to the Classic UiSlotLayout. All text and diagrams here are example game content.
// Assign a sprite to use the game's own symbol in the illustrated boards.
[RequireComponent(typeof(UiSlotLayout))]
public sealed class NativeHowToPlayExample : MonoBehaviour
{
    public Sprite symbol;
    private UiSlotLayout layout;
    private bool expanded;
    private Image pulse;
    private bool animate;

    private void OnEnable()
    {
        layout = GetComponent<UiSlotLayout>();
        layout.HowToPlayWidth = 780;
        layout.HowToPlayHeight = 488;
        layout.HowToPlayHeaderHeight = 56;
        layout.HowToPlayContent = Build;
    }

    private void OnDisable()
    {
        if (layout && layout.HowToPlayContent == Build)
            layout.HowToPlayContent = null;
    }

    private void Update()
    {
        if (animate && pulse)
            pulse.canvasRenderer.SetAlpha(.8f + .2f * Mathf.Sin(Time.unscaledTime * 3f));
    }

    private static readonly Color Gold = new Color32(255, 208, 96, 255);
    private static readonly Color Slate = new Color32(53, 55, 64, 255);
    private static readonly string[] Titles = { "Rows", "Columns", "Diagonals" };
    private static readonly string[] Copy = {
        "Read across a row. The highlighted symbols show a horizontal match.",
        "Read down a column. The highlighted symbols show a vertical match.",
        "Start in a corner and follow the diagonal through the middle."
    };

    private void Build(SlotHowToPlayContext page)
    {
        var tabs = new Button[Titles.Length];
        var cards = new RoundedBox[Titles.Length];
        var names = new TextMeshProUGUI[Titles.Length];
        var boards = new RectTransform[Titles.Length];
        var headings = new TextMeshProUGUI[Titles.Length];
        var descriptions = new TextMeshProUGUI[Titles.Length];
        var cells = new Image[Titles.Length, 9];

        for (int i = 0; i < Titles.Length; i++)
        {
            int index = i;
            cards[i] = Box(page.Content, Titles[i], Slate);
            headings[i] = Label(cards[i].transform, Titles[i], 20);
            headings[i].fontStyle = FontStyles.Bold;
            descriptions[i] = Label(cards[i].transform, Copy[i], 16);
            boards[i] = Box(cards[i].transform, "Board", new Color32(20, 21, 25, 255)).rectTransform;
            for (int j = 0; j < 9; j++)
            {
                bool lit = i == 0 ? j / 3 == 1 : i == 1 ? j % 3 == 1 : j % 4 == 0;
                var cell = Add<Image>(boards[i], "Symbol");
                cell.sprite = symbol;
                cell.preserveAspect = true;
                cell.color = lit ? Gold : new Color32(74, 79, 94, 255);
                cell.raycastTarget = false;
                cells[i, j] = cell;
            }
            tabs[i] = Key(page.FixedHeader, Titles[i], () => page.ScrollTo(cards[index].rectTransform));
            names[i] = tabs[i].GetComponentInChildren<TextMeshProUGUI>();
        }

        var detail = Key(cards[0].transform, "Details", () =>
        {
            expanded = !expanded;
            layout.RefreshHowToPlay();
        });

        var note = Label(cards[0].transform, "A row can be at the top, middle or bottom. This example highlights the middle row.", 15);
        page.LayoutChanged += () =>
        {
            float w = page.AvailableWidth;
            bool stack = w < 480;
            float side = Mathf.Min(w - 32, stack ? 144 : Mathf.Clamp(page.AvailableHeight - 32, 104, 168));
            float tab = (w - 12) / 3f;
            float noteHeight = note.GetPreferredValues(note.text, w - 32, Mathf.Infinity).y + 24;
            float y = 0;
            for (int i = 0; i < cards.Length; i++)
            {
                Place(tabs[i], i * (tab + 6), 0, tab, Mathf.Min(42, page.FixedHeader.rect.height));
                Place(boards[i], stack ? (w - side) * .5f : 16, 16, side, side);
                float pitch = (side - 12) / 3f;
                for (int j = 0; j < 9; j++)
                    Place(cells[i, j], 9 + j % 3 * pitch, 9 + j / 3 * pitch, pitch - 6, pitch - 6);

                float x = stack ? 16 : side + 36;
                float top = stack ? side + 30 : 22;
                float column = w - x - 16;
                Place(headings[i], x, top, column, 28);
                var text = descriptions[i];
                float lines = text.GetPreferredValues(text.text, column, Mathf.Infinity).y + 4;
                Place(text, x, top + 34, column, lines);
                float bottom = top + 34 + lines;
                if (i == 0) Place(detail, x, bottom + 10, Mathf.Min(110, column), 36);
                float h = Mathf.Max(side + 32, bottom + (i == 0 ? 64 : 20));
                if (i == 0 && expanded) h += noteHeight;
                Place(cards[i], 0, y, w, h);
                y += h + 12;
            }
            note.gameObject.SetActive(expanded);
            if (expanded)
                Place(note, 16, cards[0].rectTransform.rect.height - noteHeight, w - 32, noteHeight - 12);
            detail.GetComponentInChildren<TextMeshProUGUI>().text = expanded ? "Show less" : "Details";
            page.SetContentHeight(y - 12);
        };

        page.ScrollChanged += offset =>
        {
            int active = 0;
            for (int i = 1; i < cards.Length; i++)
                if (page.OffsetOf(cards[i].rectTransform) <= offset + 8) active = i;
            if (page.MaxScrollOffset > 0 && offset >= page.MaxScrollOffset - 1) active = cards.Length - 1;
            for (int i = 0; i < tabs.Length; i++)
            {
                ((RoundedBox)tabs[i].targetGraphic).FillColor = i == active ? Gold : Slate;
                names[i].color = i == active ? Color.black : Color.white;
            }
        };
        page.Opened += () => { pulse = cells[0, 4]; animate = true; };
        page.Closed += () => animate = false;
        page.Disposed += () => { animate = false; pulse = null; };
    }

    private static T Add<T>(Transform parent, string name) where T : Component
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return go.AddComponent<T>();
    }

    private static RoundedBox Box(Transform parent, string name, Color color)
    {
        var box = Add<RoundedBox>(parent, name);
        box.SetCornerRadius(12);
        box.SetBorderSize(0);
        box.FillColor = color;
        box.raycastTarget = false;
        return box;
    }

    private static TextMeshProUGUI Label(Transform parent, string text, int size)
    {
        var label = Add<TextMeshProUGUI>(parent, "Text");
        label.text = text;
        label.fontSize = size;
        label.raycastTarget = false;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Left;
        return label;
    }

    private static Button Key(Transform parent, string text, UnityEngine.Events.UnityAction click)
    {
        var box = Box(parent, text, new Color32(32, 34, 41, 255));
        box.raycastTarget = true;
        var button = box.gameObject.AddComponent<Button>();
        button.targetGraphic = box;
        button.onClick.AddListener(click);
        var label = Label(box.transform, text, 15);
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = 8;
        label.fontSizeMax = 15;
        var rect = label.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(4, 0);
        rect.offsetMax = new Vector2(-4, 0);
        return button;
    }

    private static void Place(Component item, float x, float y, float width, float height)
    {
        var r = (RectTransform)item.transform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
        r.anchoredPosition = new Vector2(x, -y);
        r.sizeDelta = new Vector2(width, height);
    }
}
