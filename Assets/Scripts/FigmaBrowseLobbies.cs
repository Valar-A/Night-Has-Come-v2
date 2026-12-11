using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Browse Lobbies screen from the HTML prototype: search by code, Refresh, and a ledger of public rooms
// (Code / Players / Status / Join). Six row objects live in the hierarchy and are reused for the results.
internal sealed class FigmaBrowseLobbies : MonoBehaviour
{
    internal const int MaxRows = 6;
    private const float RowHeight = 53, FirstRow = 286;

    internal readonly struct Room
    {
        internal readonly string Code;
        internal readonly int Players, Capacity;
        internal readonly bool Open;
        internal Room(string code, int players, int capacity, bool open) { Code = code; Players = players; Capacity = capacity; Open = open; }
    }

    [SerializeField] private RectTransform _content, _plate, _refreshIcon;
    [SerializeField] private CanvasGroup _fade;
    [SerializeField] private TMP_InputField _search;
    [SerializeField] private MenuControl _refresh, _back;
    [SerializeField] private TMP_Text _status;
    [SerializeField] private GameObject[] _rows = new GameObject[MaxRows];
    [SerializeField] private TMP_Text[] _codes = new TMP_Text[MaxRows], _counts = new TMP_Text[MaxRows], _tags = new TMP_Text[MaxRows];
    [SerializeField] private Image[] _dots = new Image[MaxRows];
    [SerializeField] private MenuControl[] _joins = new MenuControl[MaxRows];

    private readonly List<Room> _rooms = new();
    private readonly string[] _rowCodes = new string[MaxRows];
    private bool _loading, _failed;
    private string _message = "";
    private Action<string> _join;
    [SerializeField] private GameObject _skeleton;
    [SerializeField] private MenuControl _retry;

    internal Button Back => _back.Button;

    internal static FigmaBrowseLobbies Prepare(RectTransform page) =>
        page.TryGetComponent(out FigmaBrowseLobbies view) ? view : Build(page);

    internal static FigmaBrowseLobbies Build(RectTransform page)
    {
        var view = page.gameObject.AddComponent<FigmaBrowseLobbies>();
        view.BuildHierarchy(page);
        return view;
    }

    private void BuildHierarchy(RectTransform page)
    {
        _content = MenuKit.Content(page, "Browse Scene", child => child.name == "Status");
        _fade = _content.GetComponent<CanvasGroup>();
        MenuKit.Title(_content, "Browse Lobbies");
        _plate = MenuKit.Plate(_content, "Public Rooms Plate", 180, 198.8f, 1080, 322.7f, flat: false);

        _search = SearchField(_content);
        _refresh = MenuKit.Button(_content, "Refresh", "Refresh", 1151, 198, 108.4f, 42, MenuKit.Style.Secondary);
        var label = (RectTransform)_refresh.Label.transform;
        label.offsetMin = new Vector2(MenuKit.C(26), 0);
        var icon = MenuKit.Text(_refresh.transform, "Refresh Icon", "↻", 16, 12, 18, 18, MenuKit.Inter, 18, MenuKit.Ink);
        icon.alignment = TextAlignmentOptions.Center;
        _refreshIcon = icon.rectTransform;
        _refreshIcon.pivot = new Vector2(.5f, .5f);
        _refreshIcon.anchoredPosition += new Vector2(MenuKit.C(9), -MenuKit.C(9));

        string[] heads = { "CODE", "PLAYERS", "STATUS", "JOIN" };
        float[] xs = { 180, 457, 727, 1007 };
        for (int i = 0; i < heads.Length; i++)
        {
            var th = MenuKit.Text(_content, "Header " + heads[i], heads[i], xs[i], 250.5f, i == 3 ? 252.5f : 240, 35.5f,
                MenuKit.Inter, 12, MenuKit.Blue, FontWeight.SemiBold);
            th.characterSpacing = 12;
            if (i == 3) th.alignment = TextAlignmentOptions.MidlineRight;
        }
        MenuKit.Fill(_content, "Header Divider", 180, 285, 1080, 1, MenuKit.Line);

        var rows = MenuKit.Box(_content, "Rows", 180, FirstRow, 1080, RowHeight * MaxRows);
        for (int i = 0; i < MaxRows; i++) BuildRow(rows, i);

        var loading=MenuKit.Box(_content,"Loading Rows",180,FirstRow,1080,159);
        for(int i=0;i<3;i++)
        {
            foreach(float x in new[]{0f,277f,547f,1024f}) MenuKit.Fill(loading,"Skeleton",x,20+i*RowHeight,52,10,MenuKit.Line);
            MenuKit.Fill(loading,"Divider",0,(i+1)*RowHeight-1,1080,1,MenuKit.Line);
        }
        _skeleton=loading.gameObject;
        _skeleton.SetActive(false);
        _retry=MenuKit.Button(_content,"Retry","Retry",1190,300,70,42,MenuKit.Style.Secondary);
        _retry.gameObject.SetActive(false);

        _status = page.Find("Status").GetComponent<TMP_Text>();
        _status.font = MenuKit.Inter;
        _status.fontSize = MenuKit.C(14);
        _status.enableAutoSizing = false;
        _status.alignment = TextAlignmentOptions.MidlineLeft;
        _status.color = MenuKit.Muted;
        _status.raycastTarget = false;
        _status.text = "";

        _back = MenuKit.Footer(_content);
        Layout(0, true);
    }

    private void BuildRow(RectTransform parent, int i)
    {
        var row = MenuKit.Box(parent, "Room Row " + (i + 1), 0, RowHeight * i, 1080, RowHeight);
        _rows[i] = row.gameObject;
        _codes[i] = MenuKit.Text(row, "Code", "-----", 0, 0, 240, RowHeight, MenuKit.Mono, 16, MenuKit.AccentLight);
        _codes[i].characterSpacing = 11;
        _counts[i] = MenuKit.Text(row, "Players", "0 / 0", 277, 0, 220, RowHeight, MenuKit.Inter, 13, MenuKit.Ink);
        _dots[i] = MenuKit.Fill(row, "Status Dot", 547, 23.5f, 6, 6, MenuKit.AccentLight);
        _dots[i].sprite = MenuKit.DotSprite;
        _tags[i] = MenuKit.Text(row, "Status", "OPEN", 560, 0, 200, RowHeight, MenuKit.Inter, 12, MenuKit.AccentLight);
        _tags[i].characterSpacing = 12;
        _joins[i] = MenuKit.Button(row, "Join", "Join", 1024, 10.5f, 56.6f, 32, MenuKit.Style.Secondary);
        MenuKit.Fill(row, "Divider", 0, RowHeight - 1, 1080, 1, MenuKit.Line);
        row.gameObject.SetActive(false);
    }

    private static TMP_InputField SearchField(Transform parent)
    {
        var root = MenuKit.Box(parent, "Search lobby code", 180, 198, 330, 42);
        var background = root.gameObject.AddComponent<Image>();
        background.sprite=MenuKit.Wash;
        background.color = new Color32(25,50,80,80);
        MenuKit.Fill(root,"Search Underline",0,41,330,1,MenuKit.Line);
        var area = MenuKit.Box(root, "Text Area", 5, 0, 304, 42);
        area.gameObject.AddComponent<RectMask2D>();
        var placeholder = MenuKit.Text(area, "Placeholder", "Search lobby code", 0, 0, 304, 42, MenuKit.Inter, 16, new Color32(155, 169, 180, 255));
        var text = MenuKit.Text(area, "Text", "", 0, 0, 304, 42, MenuKit.Inter, 16, MenuKit.Ink);
        var input = root.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = background;
        input.transition = Selectable.Transition.None;
        input.textViewport = area;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.characterLimit = 5;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.richText = false;
        input.caretColor = MenuKit.AccentLight;
        input.customCaretColor = true;
        return input;
    }

    internal void Init(Action<string> join, Action refresh)
    {
        _join = join;
        _search.onValidateInput = (_, _, c) => c >= 'a' && c <= 'z' ? (char)(c - 32) : char.IsLetterOrDigit(c) && c < 128 ? c : '\0';
        _search.onValueChanged.AddListener(_ => Render());
        _refresh.Button.onClick.AddListener(() => refresh());
        _retry.Button.onClick.AddListener(() => { UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(_refresh.gameObject); refresh(); });
        for (int i = 0; i < MaxRows; i++)
        {
            int row = i;
            _joins[i].Button.onClick.AddListener(() => { if (_rowCodes[row] != null) _join?.Invoke(_rowCodes[row]); });
        }
    }

    internal void Enter()
    {
        _search.text = "";
        StartCoroutine(MenuKit.Arrive(_fade, _content));
    }

    internal void Loading()
    {
        _loading = true;
        _failed = false;
        _message = "";
        Render();
    }

    internal void Failure(string message)
    {
        _loading = false;
        _failed = true;
        _message = message;
        Render();
    }

    internal void Message(string message)
    {
        _message = message;
        Render();
    }

    internal void Show(IEnumerable<Room> rooms)
    {
        _loading = _failed = false;
        _message = "";
        _rooms.Clear();
        _rooms.AddRange(rooms);
        Render();
    }

    private void Update()
    {
        if (_loading) _refreshIcon.localRotation = Quaternion.Euler(0, 0, -Time.unscaledTime * 360f / .76f);
        else if (_refreshIcon.localRotation != Quaternion.identity) _refreshIcon.localRotation = Quaternion.identity;
    }

    private void Render()
    {
        string filter = _search.text.ToUpperInvariant();
        int shown = 0;
        if (!_failed)
            foreach (var room in _rooms)
            {
                if (shown == MaxRows) break;
                if (!room.Code.ToUpperInvariant().Contains(filter)) continue;
                bool full = !room.Open || room.Players >= room.Capacity;
                _rows[shown].SetActive(true);
                _rowCodes[shown] = room.Code;
                _codes[shown].text = room.Code;
                _counts[shown].text = $"{room.Players} / {room.Capacity}";
                _tags[shown].text = full ? "FULL" : "OPEN";
                _tags[shown].color = _dots[shown].color = full ? MenuKit.Muted : MenuKit.AccentLight;
                _joins[shown].Interactable = !full;
                shown++;
            }
        for (int i = shown; i < MaxRows; i++)
        {
            _rows[i].SetActive(false);
            _rowCodes[i] = null;
        }

        string status = _message;
        if (string.IsNullOrEmpty(status))
        {
            if (_loading && shown == 0) status = "";
            else if (!_loading && shown == 0) status = _rooms.Count > 0 ? "No lobbies match this code." : "No public lobbies available.";
        }
        _skeleton.SetActive(_loading && shown == 0);
        _retry.gameObject.SetActive(_failed);
        _status.text = status;
        _status.color = _failed ? MenuKit.DangerText : MenuKit.Muted;
        Layout(shown, !string.IsNullOrEmpty(status));
    }

    // The plate grows with its rows, like the HTML table.
    private void Layout(int rows, bool status)
    {
        float height = 163.1f + RowHeight * rows + (status ? 64 : 0);
        _plate.sizeDelta = new Vector2(_plate.sizeDelta.x, MenuKit.C(height));
        FigmaMainMenu.Place(_status.rectTransform, MenuKit.C(180), MenuKit.C(FirstRow + RowHeight * rows + 14),
            MenuKit.C(1080), MenuKit.C(50));
    }
}
