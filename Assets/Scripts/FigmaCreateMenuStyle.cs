using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static FigmaMenuLayout;

internal sealed class FigmaCreateMenuStyle
{
    internal const int MinPlayers = 5;
    internal const int MaxPlayers = 10;
    private readonly TMP_Text _count, _mafiaHint;
    private readonly Control _fewer, _more, _two, _three, _public, _private, _confirm;
    private readonly Button[][] _rows;
    internal FigmaMenuPageMotion Motion { get; }

    internal FigmaCreateMenuStyle(RectTransform root, FigmaMainMenuStyle theme)
    {
        foreach (Transform child in root)
            if (child.name == "Text" || child.name == "Silver Rule" || child.name.EndsWith(" Checkbox", System.StringComparison.Ordinal))
                child.gameObject.SetActive(false);

        ApplyShade(root);
        var plate = Fill(root, "Create Settings Panel", 240, 264, 826, 408, new Color32(190, 206, 222, 155));
        AddSurfaceFill(plate, theme.CardSprite, 826, 408, PanelFill);
        plate.transform.SetSiblingIndex(1);
        var title = Heading(root, "Create Heading", "Create Lobby");

        var font = theme.Inter;
        RowName(root, "Players", 315, font);
        Text(root, "Players Hint", "Total seats at the table.", 286, 343, 445, 27, 16, font, Muted);
        RowName(root, "Mafia", 394, font);
        _mafiaHint = Text(root, "Mafia Hint", "", 286, 424, 500, 27, 16, font, Muted);
        RowName(root, "Visibility", 472, font);
        Text(root, "Visibility Hint", "Private rooms require an invite code.", 286, 501, 490, 25, 16, font, Muted);
        Fill(root, "Players Rule", 286, 386, 734, 1, Divider);
        Fill(root, "Mafia Rule", 286, 463, 734, 1, Divider);
        Fill(root, "Visibility Rule", 286, 542, 734, 1, Divider);

        _count = root.Find("Player Count").GetComponent<TMP_Text>();
        Place(_count.rectTransform, 892, 313, 72, 56);
        Format(_count, "", 25, font, FigmaMainMenuStyle.Ink, TextAlignmentOptions.Center);
        var status = root.Find("Status").GetComponent<TMP_Text>();
        Place(status.rectTransform, 286, 628, 738, 33);
        Format(status, "", 16, font, Muted);

        var focus = new FigmaMenuFocus();
        _fewer = new Control(root, "Fewer players", "−", 836, 313, 56, 56, theme, focus);
        _more = new Control(root, "More players", "+", 964, 313, 56, 56, theme, focus);
        _two = new Control(root, "Two Mafia", "2", 898, 401, 56, 49, theme, focus);
        _three = new Control(root, "Three Mafia", "3", 964, 401, 56, 49, theme, focus);
        _public = new Control(root, "Public", "Public", 834, 479, 84, 49, theme, focus);
        AddPrivateButton(root);
        _private = new Control(root, "Private", "Private", 928, 479, 92, 49, theme, focus);
        _confirm = new Control(root, "Confirm", "Confirm  →", 880, 571, 140, 56, theme, focus);
        var back = root.Find("Cancel").GetComponent<Button>();
        Footer(root, back, font, focus);

        _rows = new[]
        {
            new[] { _fewer.Button, _more.Button },
            new[] { _two.Button, _three.Button },
            new[] { _public.Button, _private.Button },
            new[] { _confirm.Button },
            new[] { back }
        };
        Motion = new FigmaMenuPageMotion(root, new Transform[] { title.transform, plate.transform });
    }

    internal static bool AllowsMafia(int players, int mafia) => mafia * 2 < players;

    internal void Refresh(int players, int mafia, bool isPublic)
    {
        _count.text = players.ToString();
        bool threeAllowed = AllowsMafia(players, 3);
        _mafiaHint.text = threeAllowed ? "Fewer than half the players." : "3 Mafia requires at least 7 players.";
        _mafiaHint.color = threeAllowed ? Muted : ErrorInk;
        _fewer.SetState(players > MinPlayers);
        _more.SetState(players < MaxPlayers);
        _two.SetState(true, mafia == 2);
        _three.SetState(threeAllowed, mafia == 3);
        _public.SetState(true, isPublic);
        _private.SetState(true, !isPublic);
        _confirm.SetState(AllowsMafia(players, mafia), selected: true);
        UpdateNavigation();
    }

    private void UpdateNavigation()
    {
        var events = EventSystem.current;
        for (int row = 0; row < _rows.Length; row++)
        {
            var buttons = _rows[row];
            for (int column = 0; column < buttons.Length; column++)
            {
                var button = buttons[column];
                var opposite = buttons[buttons.Length - 1 - column];
                button.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = column > 0 && opposite.interactable ? opposite : null,
                    selectOnRight = column == 0 && buttons.Length > 1 && opposite.interactable ? opposite : null,
                    selectOnUp = AvailableInRow((row + _rows.Length - 1) % _rows.Length, column),
                    selectOnDown = AvailableInRow((row + 1) % _rows.Length, column)
                };
                if (!button.interactable && events != null && events.currentSelectedGameObject == button.gameObject)
                    events.SetSelectedGameObject(opposite.gameObject);
            }
        }
    }

    private Button AvailableInRow(int row, int column)
    {
        var buttons = _rows[row];
        int index = Mathf.Min(column, buttons.Length - 1);
        return buttons[index].interactable ? buttons[index] : buttons[buttons.Length - 1 - index];
    }

    private static void RowName(Transform root, string text, float y, TMP_FontAsset font)
    {
        var label = Text(root, text + " Heading", text, 286, y, 425, 29, 19, font, FigmaMainMenuStyle.Ink);
        label.fontStyle = FontStyles.Bold;
    }

    private static void AddPrivateButton(RectTransform root)
    {
        var privateButton = Child(root, "Private", 0, 0, 0, 0);
        var image = privateButton.gameObject.AddComponent<Image>();
        var button = privateButton.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        Child(privateButton, "Label", 0, 0, 0, 0).gameObject.AddComponent<TextMeshProUGUI>();
    }

    private sealed class Control
    {
        internal Button Button { get; }
        private readonly TMP_Text _label;
        private readonly Image _border, _surface, _focusEdge;
        private bool _selected;
        private float _highlight;

        internal Control(Transform root, string name, string value, float x, float y, float width,
            float height, FigmaMainMenuStyle theme, FigmaMenuFocus focus)
        {
            Button = root.Find(name).GetComponent<Button>();
            Place((RectTransform)Button.transform, x, y, width, height);
            _label = Button.transform.Find("Label").GetComponent<TMP_Text>();
            Place(_label.rectTransform, 0, 0, width, height);
            Format(_label, value, 17, theme.Inter, FigmaMainMenuStyle.Ink, TextAlignmentOptions.Center);
            _label.fontStyle = FontStyles.Bold;
            _border = (Image)Button.targetGraphic;
            _surface = AddSurfaceFill(_border, theme.CardSprite, width, height, Color.clear);
            _focusEdge = Fill(Button.transform, "Focus Edge", 2, 4, 2, height - 8, Color.clear);
            FigmaMenuButtonMotion.Attach(Button, focus, strength =>
            {
                _highlight = strength;
                Paint();
            });
        }

        internal void SetState(bool enabled, bool selected = false)
        {
            Button.interactable = enabled;
            _selected = selected;
            Paint();
        }

        private void Paint()
        {
            bool enabled = Button.interactable;
            var idleBorder = _selected ? Color.white : (Color)new Color32(180, 203, 224, 124);
            _border.color = enabled ? Color.Lerp(idleBorder, Color.white, _highlight) : new Color32(106, 118, 140, 70);
            _surface.color = enabled && _selected ? ActionFill : Color.clear;
            _label.color = enabled
                ? _selected ? FigmaMainMenuStyle.Ice : FigmaMainMenuStyle.Ink
                : new Color32(132, 148, 169, 160);
            _focusEdge.color = new Color(.50f, .73f, .95f, enabled ? _highlight : 0f);
        }
    }
}
