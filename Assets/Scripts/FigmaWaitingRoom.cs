using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static FigmaMenuLayout;

internal sealed class FigmaLeaveDialog
{
    private readonly CanvasGroup _page;
    private readonly GameObject _root;
    private readonly Button _stay;
    private readonly Action _focusFirst;
    private GameObject _previous;
    internal bool IsOpen => _root.activeSelf;

    internal FigmaLeaveDialog(RectTransform frame, TMP_FontAsset font,
        Func<Transform, string, string, float, float, float, float, Action, bool, Button> button, Action focusFirst)
    {
        _page = FigmaMenuPageMotion.Group(frame);
        _focusFirst = focusFirst;
        var shade = Fill(frame, "Leave Confirmation", 0, 0, 1920, 1080, new Color32(4, 9, 19, 180));
        shade.raycastTarget = true;
        _root = shade.gameObject;
        _root.AddComponent<CanvasGroup>().ignoreParentGroups = true;
        var panel = Fill(shade.transform, "Dialog Panel", 692, 401, 536, 278, FigmaMainMenuStyle.Ice);
        Fill(panel.transform, "Panel Fill", 1, 1, 534, 276, PanelFill);
        Text(panel.transform, "Title", "Leave lobby?", 38, 28, 460, 63, 54,
            Resources.Load<TMP_FontAsset>("FigmaUI/Menu Serif"), FigmaMainMenuStyle.Ink);
        Text(panel.transform, "Leave Hint", "You’ll return to the main menu.", 38, 97, 460, 43, 20, font, Muted);
        _stay = button(panel.transform, "Stay", "Stay", 212, 181, 130, 57, Stay, true);
        var leave = button(panel.transform, "Leave", "Leave", 358, 181, 130, 57,
            () => NetworkBootstrap.Instance?.LeaveToMainMenu(), true);
        _stay.navigation = NavigateTo(leave);
        leave.navigation = NavigateTo(_stay);
        _root.SetActive(false);
    }

    internal void Toggle()
    {
        if (IsOpen) { Stay(); return; }
        if (!_page.interactable) return;
        var events = EventSystem.current;
        _previous = events?.currentSelectedGameObject;
        _page.interactable = _page.blocksRaycasts = false;
        _root.SetActive(true);
        if (events != null) events.SetSelectedGameObject(_stay.gameObject, new AxisEventData(events));
    }

    private void Stay()
    {
        _root.SetActive(false);
        _page.interactable = _page.blocksRaycasts = true;
        if (_previous != null && _previous.activeInHierarchy &&
            _previous.TryGetComponent<Selectable>(out var control) && control.IsInteractable())
            EventSystem.current?.SetSelectedGameObject(_previous);
        else _focusFirst();
        _previous = null;
    }

    private static Navigation NavigateTo(Selectable other) => new()
    {
        mode = Navigation.Mode.Explicit, selectOnLeft = other, selectOnRight = other,
        selectOnUp = other, selectOnDown = other
    };
}

internal sealed class FigmaWaitingRoom
{
    internal readonly struct Player
    {
        internal readonly string Name;
        internal readonly int Character;
        internal Player(string name, int character) { Name = name; Character = character; }
    }

    private sealed class Row
    {
        internal RectTransform Root;
        internal TMP_Text Name, Character, Status;
        internal RawImage Portrait;
    }

    private readonly GameObject _root;
    private readonly TMP_FontAsset _inter, _mono;
    private readonly Texture2D _portraits;
    private readonly TMP_Text _count, _code, _reason, _hint, _seats;
    private readonly Button _copy, _start, _back;
    private readonly Row[] _rows = new Row[CharacterSelectionCatalog.CharacterCount];
    private readonly FigmaLeaveDialog _dialog;
    private readonly FigmaMenuFocus _focus = new();
    private string _lastCode;
    private int _lastSeats = -1;
    private readonly RectTransform _roster, _rosterFill;

    internal FigmaWaitingRoom(Action start)
    {
        _root = new GameObject("Figma Waiting Room", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = _root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 115;
        var scaler = _root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        _inter = MakeFont("InterMenu");
        _mono = MakeFont("JetBrainsMono-Regular");
        _portraits = Resources.Load<Texture2D>("FigmaUI/CharacterPortraits");

        MenuClassroomVideo.Background(_root.transform);
        var frame = FigmaMenu.Rect(_root.transform, "Design Frame", 0, 0, 1920, 1080);
        var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = 16f / 9f;
        Fill(frame, "Waiting Shade", 0, 0, 1920, 1080, new Color32(7, 16, 32, 145));
        var title = Heading(frame, "Waiting Heading", "Waiting Room");

        _roster = Panel(frame, "Roster Panel", 240, 700, 430, out _rosterFill);
        var serif = Resources.Load<TMP_FontAsset>("FigmaUI/Menu Serif");
        Text(_roster, "Roster Heading", "Player roster", 46, 35, 390, 61, 45, serif, FigmaMainMenuStyle.Ink);
        _count = Text(_roster, "Player Count", "", 430, 38, 224, 55, 15, _inter, Muted, TextAlignmentOptions.MidlineRight);
        _count.characterSpacing = 3;
        Fill(_roster, "Header Rule", 46, 107, 608, 1, Divider);
        for (int i = 0; i < _rows.Length; i++) _rows[i] = BuildRow(i);

        var codePanel = Panel(frame, "Code Panel", 978, 702, 366, out _);
        var codeLabel = Text(codePanel, "Code Label", "LOBBY CODE", 46, 39, 600, 30, 15, _inter, Muted);
        codeLabel.characterSpacing = 5;
        _code = Text(codePanel, "Lobby Code", "", 46, 72, 600, 78, 58, _mono, FigmaMainMenuStyle.Ice);
        _code.characterSpacing = 12;
        _seats = Text(codePanel, "Seats", "", 46, 154, 610, 35, 18, _inter, Muted);
        Fill(codePanel, "Action Rule", 46, 208, 610, 1, Divider);
        _copy = Button(codePanel, "Copy Code", "Copy Code", 46, 226, 149, 56, Copy, true);
        _start = Button(codePanel, "Start Game", "Start Game  →", 483, 226, 173, 56, start, true);
        _hint = Text(codePanel, "Copy Hint", "Share this code with friends.", 46, 292, 290, 36, 16, _inter, Muted);
        _reason = Text(codePanel, "Start Reason", "", 299, 292, 357, 36, 16, _inter, Muted, TextAlignmentOptions.MidlineRight);
        _back = Button(frame, "Back", "Back", 240, 1010, 145, 53, () => Back(), false);
        Footer(frame, _back, _inter, _focus);
        _dialog = new FigmaLeaveDialog(frame, _inter, Button, FocusFirst);
        // Keep the dialog above all other frame children.
        var motion = new FigmaMenuPageMotion(frame, new Transform[] { title.transform, _roster, codePanel });
        var input = _root.AddComponent<FigmaCharacterInput>();
        input.Motion = motion;
        input.Back = Back;
        input.FocusFirst = FocusFirst;
        _root.SetActive(false);
    }

    private static TMP_FontAsset MakeFont(string name)
    {
        var font = Resources.Load<Font>("FigmaUI/" + name);
        return font == null ? null : TMP_FontAsset.CreateFontAsset(font);
    }

    private static RectTransform Panel(Transform parent, string name, float x, float width, float height, out RectTransform fill)
    {
        var panel = Fill(parent, name, x, 264, width, height, Divider).rectTransform;
        fill = Fill(panel, "Panel Fill", 1, 1, width - 2, height - 2, PanelFill).rectTransform;
        return panel;
    }

    private Row BuildRow(int index)
    {
        const float height = 57;
        var root = Child(_roster, "Player Row " + (index + 1), 46, 108 + height * index, 608, height);
        Fill(root, "Row Rule", 0, height - 1, 608, 1, Divider);
        var portrait = Child(root, "Portrait", 0, 8, 40, 40).gameObject.AddComponent<RawImage>();
        portrait.raycastTarget = false;
        return new Row
        {
            Root = root, Portrait = portrait,
            Name = Text(root, "Name", "", 55, 3, 340, 29, 19, _inter, FigmaMainMenuStyle.Ink),
            Character = Text(root, "Character", "", 55, 29, 340, 24, 16, _inter, Muted),
            Status = Text(root, "Ready State", "", 400, 0, 208, 57, 16, _inter, Muted, TextAlignmentOptions.MidlineRight)
        };
    }

    private Button Button(Transform parent, string name, string value, float x, float y, float w, float h, Action action, bool styled)
    {
        var edge = Fill(parent, name, x, y, w, h, Divider);
        edge.raycastTarget = true;
        var button = edge.gameObject.AddComponent<Button>();
        button.targetGraphic = edge;
        button.onClick.AddListener(() => action());
        if (styled) Fill(edge.transform, "Button Fill", 1, 1, w - 2, h - 2, ActionFill);
        Text(edge.transform, "Label", value, 0, 0, w, h, 19, _inter,
            FigmaMainMenuStyle.Ink, TextAlignmentOptions.Center);
        if (styled) FigmaMenuButtonMotion.Attach(button, _focus, strength =>
            edge.color = Color.Lerp(Divider, FigmaMainMenuStyle.Ice, strength));
        return button;
    }

    internal void Render(string code, int capacity, IReadOnlyList<Player> players, bool host, bool ready, int minimum)
    {
        if (_lastCode != code)
        {
            _code.text = string.IsNullOrEmpty(code) ? "—" : code;
            _hint.text = "Share this code with friends.";
            _lastCode = code;
        }
        _copy.interactable = !string.IsNullOrEmpty(code);
        _count.text = $"{players.Count} / {capacity} players";
        if (_lastSeats != capacity) _seats.text = $"{capacity} seats";
        _lastSeats = capacity;
        for (int i = 0; i < _rows.Length; i++)
        {
            var row = _rows[i];
            row.Root.gameObject.SetActive(i < players.Count);
            if (i >= players.Count) continue;
            var player = players[i];
            bool hasCharacter = CharacterSelectionCatalog.IsValid(player.Character);
            row.Name.text = player.Name;
            row.Character.text = hasCharacter ? CharacterSelectionCatalog.GetName(player.Character) : "Choosing character";
            row.Status.text = hasCharacter ? "●  Ready" : "○  Not ready";
            row.Status.color = hasCharacter ? FigmaMainMenuStyle.Ice : Muted;
            bool hasPortrait = hasCharacter && player.Character < 6 && _portraits != null;
            row.Portrait.enabled = hasPortrait;
            if (hasPortrait)
            {
                row.Portrait.texture = _portraits;
                row.Portrait.uvRect = new Rect(player.Character % 3 / 3f, (1 - player.Character / 3) / 2f, 1f / 3f, .5f);
            }
        }
        float height = Mathf.Max(280, 148 + 57 * Mathf.Min(players.Count, _rows.Length));
        _roster.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        _rosterFill.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height - 2);
        _start.gameObject.SetActive(host);
        _start.interactable = host && ready && players.Count >= minimum;
        FigmaMenuPageMotion.Group(_start.transform).alpha = _start.interactable ? 1 : .4f;
        _reason.text = !host ? "Waiting for host…" : players.Count < minimum ? $"Need {minimum} players to start." :
            !ready ? "Waiting for everyone to be ready." : "";
        Link(_copy, _back, _start.interactable ? _start : _back);
        Link(_start, _copy, _back);
        Link(_back, _start.interactable ? _start : _copy, _copy);
        if (!_dialog.IsOpen && EventSystem.current?.currentSelectedGameObject == _start.gameObject && !_start.interactable)
            FocusFirst();
    }

    private static void Link(Button button, Selectable previous, Selectable next) =>
        button.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = previous,
            selectOnDown = next, selectOnLeft = previous, selectOnRight = next };

    private void FocusFirst() => EventSystem.current?.SetSelectedGameObject((_copy.interactable ? _copy : _back).gameObject);

    private void Copy()
    {
        if (!_copy.interactable) return;
        GUIUtility.systemCopyBuffer = _lastCode;
        _hint.text = "Code copied";
    }

    private void Back() => _dialog.Toggle();

    internal void SetVisible(bool visible)
    {
        if (_root.activeSelf != visible) _root.SetActive(visible);
    }

    internal void Dispose()
    {
        UnityEngine.Object.Destroy(_root);
        foreach (var font in new[] { _inter, _mono })
        {
            if (font == null) continue;
            foreach (var atlas in font.atlasTextures) UnityEngine.Object.Destroy(atlas);
            UnityEngine.Object.Destroy(font.material);
            UnityEngine.Object.Destroy(font);
        }
    }
}

