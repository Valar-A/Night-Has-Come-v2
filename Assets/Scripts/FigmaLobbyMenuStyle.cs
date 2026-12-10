using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static FigmaMenuLayout;

internal static class FigmaLobbyMenuStyle
{
    private static readonly string[] Names = { "Join Lobby", "Create Lobby", "Browse Lobby" };
    private static readonly string[] Descriptions =
    {
        "Enter with an invite code.",
        "Set the rules and host a room.",
        "Find a public room with open seats."
    };

    internal static FigmaMenuPageMotion Configure(RectTransform root, FigmaMainMenuStyle theme)
    {
        ApplyShade(root);
        var title = Heading(root, "Lobby Heading", "Enter the lobby");
        var status = root.Find("Status").GetComponent<TMP_Text>();
        if (theme.Inter != null) status.font = theme.Inter;
        status.color = Muted;
        status.fontSize = 18;

        var focus = new FigmaMenuFocus();
        var buttons = new Button[Names.Length + 1];
        var stagger = new Transform[Names.Length + 1];
        stagger[0] = title.transform;
        for (int i = 0; i < Names.Length; i++)
        {
            var button = root.Find(Names[i]).GetComponent<Button>();
            buttons[i] = button;
            stagger[i + 1] = button.transform;
            ConfigureCard(button, i, theme, focus);
        }

        var back = root.Find("Exit").GetComponent<Button>();
        buttons[^1] = back;
        Footer(root, back, theme.Inter, focus);

        FigmaMenuFocus.ConnectVertical(buttons);
        return new FigmaMenuPageMotion(root, stagger);
    }

    private static void ConfigureCard(Button button, int index, FigmaMainMenuStyle theme, FigmaMenuFocus focus)
    {
        const float width = 826f;
        const float height = 92f;
        var card = (RectTransform)button.transform;
        Place(card, 240, 282 + index * 105, width, height);
        var background = (Image)button.targetGraphic;
        background.sprite = theme.CardSprite;
        background.type = Image.Type.Sliced;
        var shadow = card.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color32(0, 4, 10, 182);
        shadow.effectDistance = new Vector2(0, -5);

        var label = card.Find("Label").GetComponent<TMP_Text>();
        Place(label.rectTransform, 92, 17, 655, 31);
        Format(label, index == 2 ? "Browse Lobbies" : Names[index], 22, theme.Inter, FigmaMainMenuStyle.Ink);
        label.fontStyle = FontStyles.Bold;
        Text(card, "Route Detail", Descriptions[index], 92, 50, 655, 28, 16, theme.Inter, Muted);
        Fill(card, "Icon Divider", 71, 23, 1, 46, Divider);
        if (index == 0) Door(card);
        else Text(card, "Route Icon", index == 1 ? "+" : "≡", 13, 0, 49, height,
            24, theme.Inter, FigmaMainMenuStyle.Ice, TextAlignmentOptions.Center);

        var arrow = Text(card, "Route Chevron", "›", 768, 0, 52, height, 27, theme.Inter,
            FigmaMainMenuStyle.Ice, TextAlignmentOptions.Center);
        var accent = Fill(card, "Focus Edge", 0, 1, 3, height - 2, Color.clear);
        Vector2 cardRest = card.anchoredPosition;
        Vector2 arrowRest = arrow.rectTransform.anchoredPosition;
        var normal = new Color32(175, 193, 213, 142);
        var selected = new Color32(244, 250, 255, 233);
        FigmaMenuButtonMotion.Attach(button, focus, strength =>
        {
            background.color = Color.Lerp(normal, selected, strength);
            accent.color = new Color(0.50f, 0.73f, 0.95f, strength);
            card.anchoredPosition = cardRest + Vector2.up * (2.5f * strength);
            arrow.rectTransform.anchoredPosition = arrowRest + Vector2.right * (4f * strength);
        });
    }

    private static void Door(Transform parent)
    {
        var frame = FigmaMainMenuStyle.Ice;
        Fill(parent, "Door Top", 29, 34, 18, 1.5f, frame);
        Fill(parent, "Door Bottom", 29, 56, 18, 1.5f, frame);
        Fill(parent, "Door Left", 29, 34, 1.5f, 23.5f, frame);
        Fill(parent, "Door Right", 45.5f, 34, 1.5f, 23.5f, frame);
        Fill(parent, "Door Knob", 41, 46, 2.5f, 2.5f, frame);
    }
}

internal static class FigmaMenuLayout
{
    internal static readonly Color32 Muted = new(173, 190, 208, 255);
    internal static readonly Color32 Divider = new(127, 184, 240, 66);
    internal static readonly Color32 PanelFill = new(14, 25, 43, 250);
    internal static readonly Color32 ActionFill = new(20, 40, 74, 255);
    internal static readonly Color32 ErrorInk = new(242, 168, 172, 255);

    internal static Image AddSurfaceFill(Image border, Sprite sprite, float width, float height, Color color)
    {
        border.sprite = sprite;
        border.type = Image.Type.Sliced;
        border.fillCenter = false;
        var fill = Fill(border.transform, "Surface Fill", 1, 1, width - 2, height - 2, color);
        fill.transform.SetAsFirstSibling();
        return fill;
    }

    internal static void ApplyShade(RectTransform root)
    {
        var glass = root.Find("Frosted Glass");
        if (glass != null) glass.gameObject.SetActive(false);
        var shade = Fill(root, "Lobby Shade", 0, 0, 1920, 1080, new Color32(7, 16, 32, 112));
        shade.transform.SetAsFirstSibling();
    }

    internal static TMP_Text Heading(RectTransform root, string name, string value) =>
        Text(root, name, value, 240, 148, 1100, 92, 85,
            Resources.Load<TMP_FontAsset>("FigmaUI/Menu Serif"), FigmaMainMenuStyle.Ink);

    internal static void Footer(RectTransform root, Button back, TMP_FontAsset font, FigmaMenuFocus focus)
    {
        Fill(root, "Footer Rule", 240, 994, 1440, 1, new Color32(127, 184, 240, 35));
        Place((RectTransform)back.transform, 240, 1010, 145, 53);
        var label = back.transform.Find("Label").GetComponent<TMP_Text>();
        Place(label.rectTransform, 7, 0, 136, 53);
        Format(label, "←  Back", 18, font, Muted);
        FigmaMainMenuStyle.StyleTextAction(back, label, focus);
        Text(root, "Input Hints", "ESC / B  Back      ENTER  Select      ↑↓  Navigate",
            1110, 1013, 570, 44, 14, font, new Color32(173, 190, 208, 112), TextAlignmentOptions.MidlineRight);
    }

    internal static TMP_Text Text(Transform parent, string name, string value, float x, float y, float width,
        float height, float size, TMP_FontAsset font, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
    {
        var text = Child(parent, name, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
        Format(text, value, size, font, color, alignment);
        return text;
    }

    internal static void Format(TMP_Text text, string value, float size, TMP_FontAsset font, Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
    {
        if (font != null) text.font = font;
        text.text = value;
        text.fontSize = size;
        text.enableAutoSizing = false;
        text.fontStyle = FontStyles.Normal;
        text.characterSpacing = 0;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
    }

    internal static Image Fill(Transform parent, string name, float x, float y, float width, float height, Color color)
    {
        var image = Child(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    internal static RectTransform Child(Transform parent, string name, float x, float y, float width, float height)
    {
        var child = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        child.SetParent(parent, false);
        Place(child, x, y, width, height);
        return child;
    }

    internal static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }
}
