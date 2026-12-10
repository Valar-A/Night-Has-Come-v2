using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static FigmaMenuLayout;

internal sealed class FigmaBrowseMenuStyle : MonoBehaviour
{
    internal readonly struct Room
    {
        internal readonly string Code;
        internal readonly int Players, Capacity;
        internal readonly bool Open;

        internal Room(string code, int players, int capacity, bool open)
        {
            Code = code;
            Players = players;
            Capacity = capacity;
            Open = open && players < capacity;
        }
    }

    private sealed class Row
    {
        internal RectTransform Root;
        internal TMP_Text Players, Status, Dot;
        internal Button Join;
    }

    private readonly Dictionary<string, Row> _rows = new(StringComparer.Ordinal);
    private IReadOnlyList<Room> _rooms = Array.Empty<Room>();
    private readonly List<Selectable> _controls = new();
    private FigmaMainMenuStyle _theme;
    private TMP_FontAsset _mono;
    private readonly FigmaMenuFocus _focus = new();
    private RectTransform _content, _skeleton, _spinner;
    private Image _panelFill;
    private RectTransform _panel;
    private TMP_InputField _search;
    private TMP_Text _feedback;
    private Button _refresh, _retry, _back;
    private ScrollRect _scroll;
    private Action<string> _join;
    private bool _loading, _joining, _failed;
    internal FigmaMenuPageMotion Motion { get; private set; }

    internal void Configure(RectTransform root, FigmaMainMenuStyle theme, TMP_FontAsset mono, Action refresh, Action<string> join)
    {
        _theme = theme;
        _mono = mono;
        _join = join;
        foreach (Transform child in root)
            if (child.name != "Back" && child.name != "Status") child.gameObject.SetActive(false);

        ApplyShade(root);
        var heading = Heading(root, "Browse Heading", "Browse Lobbies");
        var border = Fill(root, "Browse Panel", 240, 264, 1440, 426, Color.white);
        _panel = border.rectTransform;
        _panelFill = AddSurfaceFill(border, theme.CardSprite, 1440, 426, PanelFill);
        _search = BuildSearch();
        _refresh = ActionButton(_panel, "Refresh", "Refresh", 1250, 46, 144, 56, refresh, 23);
        _spinner = Text(_refresh.transform, "Refresh Icon", "↻", 15, 11, 34, 34, 24, theme.Inter,
            Muted, TextAlignmentOptions.Center).rectTransform;
        _spinner.pivot = new Vector2(.5f, .5f);
        _spinner.anchoredPosition = new Vector2(32, -28);

        Header("CODE", 46);
        Header("PLAYERS", 396);
        Header("STATUS", 733);
        Header("JOIN", 1355);
        Fill(_panel, "Header Rule", 46, 167, 1348, 1, Divider);

        var viewport = Child(_panel, "Rows Viewport", 46, 168, 1348, 212);
        viewport.gameObject.AddComponent<RectMask2D>();
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        _content = Child(viewport, "Rows", 0, 0, 1348, 212);
        _scroll = viewport.gameObject.AddComponent<ScrollRect>();
        _scroll.viewport = viewport;
        _scroll.content = _content;
        _scroll.horizontal = false;
        _scroll.movementType = ScrollRect.MovementType.Clamped;

        _skeleton = Child(_panel, "Loading Rows", 46, 168, 1348, 212);
        Fill(_skeleton, "Loading Surface", 0, 0, 1348, 212, new Color32(14, 25, 43, 255));
        for (int i = 0; i < 3; i++)
        {
            float y = i * 70;
            foreach (float x in new[] { 0f, 350f, 687f, 1274f })
                Fill(_skeleton, "Skeleton Bar", x, y + 28, 70, 13, Divider);
            Fill(_skeleton, "Row Rule", 0, y + 69, 1348, 1, Divider);
        }
        _feedback = Text(_panel, "Browse Feedback", "", 46, 185, 1175, 50, 19, theme.Inter, Muted);
        _retry = ActionButton(_panel, "Retry", "Retry", 1286, 188, 108, 44, refresh);
        _back = root.Find("Back").GetComponent<Button>();
        Footer(root, _back, theme.Inter, _focus);
        Motion = new FigmaMenuPageMotion(root, new Transform[] { heading.transform, _panel });
        Render();
    }

    private void Header(string label, float x)
    {
        var text = Text(_panel, label + " Header", label, x, 130, 160, 35, 14, _theme.Inter, Muted);
        text.characterSpacing = 6;
        text.fontStyle = FontStyles.Bold;
    }

    private TMP_InputField BuildSearch()
    {
        var border = Fill(_panel, "Search lobby code", 46, 46, 440, 56, Color.white);
        border.raycastTarget = true;
        AddSurfaceFill(border, _theme.CardSprite, 440, 56, new Color32(10, 20, 36, 255));
        var area = Child(border.transform, "Text Area", 18, 0, 404, 56);
        area.gameObject.AddComponent<RectMask2D>();
        var input = border.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = border;
        input.textViewport = area;
        input.textComponent = Text(area, "Query", "", 0, 0, 404, 56, 22, _theme.Inter, FigmaMainMenuStyle.Ink);
        input.placeholder = Text(area, "Placeholder", "Search lobby code", 0, 0, 404, 56, 22, _theme.Inter, Muted);
        input.characterLimit = 5;
        input.contentType = TMP_InputField.ContentType.Custom;
        input.onValidateInput = (_, _, character) => FigmaJoinMenuStyle.ValidateCharacter(character);
        input.richText = false;
        input.restoreOriginalTextOnEscape = false;
        input.onValueChanged.AddListener(_ => Render());
        return input;
    }

    private Button ActionButton(Transform parent, string name, string label, float x, float y, float width,
        float height, Action action, float textOffset = 0)
    {
        var border = Fill(parent, name, x, y, width, height, Color.white);
        border.raycastTarget = true;
        var fill = AddSurfaceFill(border, _theme.CardSprite, width, height, ActionFill);
        var text = Text(border.transform, "Label", label, textOffset, 0, width - textOffset, height, 18,
            _theme.Inter, FigmaMainMenuStyle.Ink, TextAlignmentOptions.Center);
        text.fontStyle = FontStyles.Bold;
        var button = border.gameObject.AddComponent<Button>();
        button.targetGraphic = border;
        button.onClick.AddListener(() => action());
        FigmaMenuButtonMotion.Attach(button, _focus, highlight =>
            fill.color = Color.Lerp(ActionFill, new Color32(46, 78, 114, 255), highlight));
        return button;
    }

    internal void BeginLoading(bool reset = false)
    {
        if (reset)
        {
            _rooms = Array.Empty<Room>();
            _search.SetTextWithoutNotify("");
            _scroll.verticalNormalizedPosition = 1;
        }
        _loading = true;
        _joining = _failed = false;
        Render();
    }

    internal void SetRooms(IReadOnlyList<Room> rooms)
    {
        _rooms = rooms;
        _loading = _joining = _failed = false;
        Render();
    }

    internal void ShowFailure(string message)
    {
        _loading = _joining = false;
        _failed = true;
        Render();
        _feedback.text = message;
    }

    internal void ShowJoining()
    {
        _joining = true;
        Render();
    }

    private void Update()
    {
        if (_loading) _spinner.Rotate(0, 0, -260 * Time.unscaledDeltaTime);
        else if (_spinner != null) _spinner.localRotation = Quaternion.identity;
    }

    private Row CreateRow(string code)
    {
        var root = Child(_content, "Room " + code, 0, 0, 1348, 70);
        var text = Text(root, "Code", code, 0, 0, 325, 70, 21, _mono, FigmaMainMenuStyle.Ice);
        text.characterSpacing = 6;
        Fill(root, "Row Rule", 0, 69, 1348, 1, Divider);
        return new Row
        {
            Root = root,
            Players = Text(root, "Players", "", 350, 0, 310, 70, 19, _theme.Inter, FigmaMainMenuStyle.Ink),
            Dot = Text(root, "Status Dot", "•", 687, 0, 16, 70, 20, _theme.Inter, Muted),
            Status = Text(root, "Status", "", 705, 0, 240, 70, 14, _theme.Inter, Muted),
            Join = ActionButton(root, "Join", "Join", 1274, 14, 74, 42, () =>
            {
                if (!_loading && !_joining && !_failed) _join(code);
            })
        };
    }

    private void Render()
    {
        var selected = EventSystem.current?.currentSelectedGameObject;
        _controls.Clear();
        _controls.Add(_search);
        _controls.Add(_refresh);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        int count = 0;
        foreach (var room in _rooms)
        {
            if (!seen.Add(room.Code)) continue;
            if (!_rows.TryGetValue(room.Code, out var row)) _rows.Add(room.Code, row = CreateRow(room.Code));
            bool visible = !_failed && room.Code.IndexOf(_search.text, StringComparison.OrdinalIgnoreCase) >= 0;
            row.Root.gameObject.SetActive(visible);
            if (!visible) continue;
            Place(row.Root, 0, count++ * 70, 1348, 70);
            row.Players.text = $"{room.Players} / {room.Capacity}";
            row.Status.text = room.Open ? "OPEN" : "FULL";
            row.Status.color = row.Dot.color = room.Open ? FigmaMainMenuStyle.Ice : Muted;
            row.Join.interactable = room.Open;
            var graphic = (Image)row.Join.targetGraphic;
            graphic.color = room.Open ? Color.white : Divider;
            row.Join.transform.Find("Label").GetComponent<TMP_Text>().color = room.Open ? FigmaMainMenuStyle.Ink : new Color32(123, 139, 157, 255);
            if (room.Open) _controls.Add(row.Join);
        }
        var removed = new List<string>();
        foreach (var pair in _rows)
        {
            if (seen.Contains(pair.Key)) continue;
            pair.Value.Root.gameObject.SetActive(false);
            Destroy(pair.Value.Root.gameObject);
            removed.Add(pair.Key);
        }
        foreach (string code in removed) _rows.Remove(code);

        bool message = !_loading && (count == 0 || _failed || _joining);
        _feedback.gameObject.SetActive(message);
        _feedback.color = _failed ? ErrorInk : Muted;
        if (!_failed)
            _feedback.text = _joining ? "Joining lobby…" : _rooms.Count == 0
                ? "No public lobbies available." : "No lobbies match this code.";
        _retry.gameObject.SetActive(_failed);
        _skeleton.gameObject.SetActive(_loading);
        _scroll.enabled = !_loading && !_joining;
        if (_failed) _controls.Add(_retry);
        _controls.Add(_back);
        float viewportHeight = _loading ? 212 : Mathf.Clamp(count * 70, 75, 420);
        _scroll.viewport.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, viewportHeight);
        _content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(viewportHeight, count * 70));
        _panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 214 + viewportHeight);
        _panelFill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 212 + viewportHeight);

        for (int i = 0; i < _controls.Count; i++)
        {
            var control = _controls[i];
            var previous = _controls[(i + _controls.Count - 1) % _controls.Count];
            var next = _controls[(i + 1) % _controls.Count];
            control.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = previous,
                selectOnDown = next, selectOnLeft = previous, selectOnRight = next };
        }
        if (selected != null && selected.transform.IsChildOf(transform) &&
            !_controls.Exists(control => control.gameObject == selected))
            EventSystem.current.SetSelectedGameObject(_refresh.gameObject);
    }
}


